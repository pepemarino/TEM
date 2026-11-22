using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.ML.Tokenizers;

MSBuildLocator.RegisterDefaults();

string csprojPath = @"D:\ASP.NET Tests\JobBank\JobBank.Services\JobBank.Services.csproj";
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");

var graph = await RoslynGraphBuilder.BuildAsync(csprojPath, tokenizer);

Console.WriteLine($"Indexed {graph.Nodes.Count} source methods.\n");

// Compare top 5 methods: Contract-only vs. Full Concrete Implementation traversal
foreach (var item in graph.Nodes.Values
    .Select(n => new
    {
        Node = n,
        ContractTokens = graph.GetTransitiveTokenCost(n.Id, resolveInterfaces: false),
        ConcreteTokens = graph.GetTransitiveTokenCost(n.Id, resolveInterfaces: true)
    })
    .OrderByDescending(x => x.ConcreteTokens)
    .Take(5))
{
    int diExpansion = item.ConcreteTokens - item.ContractTokens;

    Console.WriteLine($"{item.Node.Id}");
    Console.WriteLine($"  Direct Tokens:              {item.Node.TokenCount}");
    Console.WriteLine($"  Transitive (Contract-Only): {item.ContractTokens}");
    Console.WriteLine($"  Transitive (Concrete DI):   {item.ConcreteTokens} (+{diExpansion} via implementations)\n");
}

public record MethodNode(string Id, string FilePath, int TokenCount)
{
    public HashSet<string> Calls { get; } = [];
    public HashSet<string> ImplementedBy { get; } = [];
}

public class SymbolGraph
{
    public Dictionary<string, MethodNode> Nodes { get; } = [];

    public int GetTransitiveTokenCost(string rootId, bool resolveInterfaces = true)
    {
        HashSet<string> visited = [];
        Queue<string> queue = new([rootId]);
        int totalTokens = 0;

        while (queue.Count > 0)
        {
            string currentId = queue.Dequeue();
            if (!visited.Add(currentId) || !Nodes.TryGetValue(currentId, out var node))
                continue;

            totalTokens += node.TokenCount;

            foreach (string calleeId in node.Calls)
            {
                if (!visited.Contains(calleeId))
                    queue.Enqueue(calleeId);
            }

            if (resolveInterfaces)
            {
                foreach (string implId in node.ImplementedBy)
                {
                    if (!visited.Contains(implId))
                        queue.Enqueue(implId);
                }
            }
        }

        return totalTokens;
    }
}

public static class RoslynGraphBuilder
{
    public static async Task<SymbolGraph> BuildAsync(string csprojPath, Tokenizer tokenizer)
    {
        using var workspace = MSBuildWorkspace.Create();
        var project = await workspace.OpenProjectAsync(csprojPath);
        _ = await project.GetCompilationAsync()
            ?? throw new InvalidOperationException("Failed to compile project.");

        var graph = new SymbolGraph();
        var implementationCache = new Dictionary<string, List<string>>();

        foreach (var document in project.Documents)
        {
            if (document.FilePath is null || document.FilePath.Contains(@"\obj\"))
                continue;

            var syntaxRoot = await document.GetSyntaxRootAsync();
            var semanticModel = await document.GetSemanticModelAsync();
            if (syntaxRoot is null || semanticModel is null)
                continue;

            var methods = syntaxRoot.DescendantNodes().OfType<MethodDeclarationSyntax>();
            foreach (var methodSyntax in methods)
            {
                if (semanticModel.GetDeclaredSymbol(methodSyntax) is not IMethodSymbol methodSymbol)
                    continue;

                string callerId = methodSymbol.OriginalDefinition.ToDisplayString();
                int tokenCount = tokenizer.CountTokens(methodSyntax.ToFullString());

                if (!graph.Nodes.TryGetValue(callerId, out var callerNode))
                {
                    callerNode = new MethodNode(callerId, document.FilePath, tokenCount);
                    graph.Nodes[callerId] = callerNode;
                }

                // If this declaration is itself an interface/abstract method, resolve its implementations
                if (IsAbstractOrInterface(methodSymbol))
                {
                    var implIds = await GetImplementationIdsAsync(methodSymbol, project.Solution, implementationCache);
                    foreach (string implId in implIds)
                    {
                        callerNode.ImplementedBy.Add(implId);
                    }
                }

                // Walk all invocations inside this method
                var invocations = methodSyntax.DescendantNodes().OfType<InvocationExpressionSyntax>();
                foreach (var invocation in invocations)
                {
                    var symbolInfo = semanticModel.GetSymbolInfo(invocation);
                    var targetSymbol = symbolInfo.Symbol as IMethodSymbol
                        ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();

                    // Ignore external DLLs (BCL / NuGet) — keep only in-source symbols
                    if (targetSymbol is null || !targetSymbol.Locations.Any(l => l.IsInSource))
                        continue;

                    var originalTarget = targetSymbol.OriginalDefinition;
                    string targetId = originalTarget.ToDisplayString();
                    callerNode.Calls.Add(targetId);

                    // Link interface/abstract targets to their concrete implementations
                    if (IsAbstractOrInterface(originalTarget))
                    {
                        var implIds = await GetImplementationIdsAsync(originalTarget, project.Solution, implementationCache);
                        foreach (string implId in implIds)
                        {
                            callerNode.Calls.Add(implId);
                        }
                    }
                }
            }
        }

        return graph;
    }

    private static bool IsAbstractOrInterface(IMethodSymbol symbol) =>
        symbol.ContainingType?.TypeKind == TypeKind.Interface || symbol.IsAbstract;

    private static async Task<List<string>> GetImplementationIdsAsync(
        IMethodSymbol symbol,
        Solution solution,
        Dictionary<string, List<string>> cache)
    {
        string key = symbol.ToDisplayString();
        if (cache.TryGetValue(key, out var cached))
            return cached;

        var implementations = await SymbolFinder.FindImplementationsAsync(symbol, solution);
        var ids = implementations
            .OfType<IMethodSymbol>()
            .Where(m => m.Locations.Any(l => l.IsInSource))
            .Select(m => m.OriginalDefinition.ToDisplayString())
            .Distinct()
            .ToList();

        cache[key] = ids;
        return ids;
    }
}
