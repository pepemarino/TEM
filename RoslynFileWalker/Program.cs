using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.FindSymbols;
using Microsoft.CodeAnalysis.MSBuild;
using Microsoft.Extensions.Configuration;
using Microsoft.ML.Tokenizers;
using System.Text;

MSBuildLocator.RegisterDefaults();

string? inputPath = string.Empty;
var tokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");

while (true)
{
    Console.Clear();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("==================================================");
    Console.WriteLine("        File Walker & TEM Sequence Analyzer       ");
    Console.WriteLine("==================================================");
    Console.ResetColor();
    Console.WriteLine("Enter path to .sln or .csproj (or 'exit'): ");

    inputPath = (Console.ReadLine() ?? string.Empty).Trim().Trim('"');
    if (inputPath.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    if (!File.Exists(inputPath))
    {
        Console.WriteLine("File does not exist. Press any key to continue...");
        Console.ReadKey();
        continue;
    }

    using var cts = new CancellationTokenSource();
    var progressTask = ShowProgressAsync(cts.Token);

    try
    {
        var graph = await RoslynGraphBuilder.BuildAsync(inputPath, tokenizer);
        cts.Cancel();
        await progressTask;

        Console.Clear();
        Console.WriteLine($"Indexed {graph.Nodes.Count} source methods across {graph.ProjectCount} project(s).\n");

        // 1. Show Top 5 Heaviest Methods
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

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"{item.Node.Id}");
            Console.WriteLine($"  Direct Tokens:              {item.Node.TokenCount}");
            Console.WriteLine($"  Transitive (Contract-Only): {item.ContractTokens}");
            Console.WriteLine($"  Transitive (Concrete DI):   {item.ConcreteTokens} (+{diExpansion} via implementations)\n");
            Console.ResetColor();
        }

        // 2. Interactive Sequence Diagram Generator for Any Method
        await RunInteractiveDiagramInspectorAsync(graph);
    }
    catch (Exception ex)
    {
        cts.Cancel();
        await progressTask;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\nError: {ex.Message}");
        Console.ResetColor();
        Console.WriteLine("Press any key to continue...");
        Console.ReadKey();
    }
}

static async Task RunInteractiveDiagramInspectorAsync(SymbolGraph graph)
{
    while (true)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("--------------------------------------------------");
        Console.WriteLine("Enter a method name to generate its Mermaid Sequence Diagram");
        Console.WriteLine("(or press Enter to load another solution/project):");
        Console.ResetColor();

        string query = (Console.ReadLine() ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(query))
            break;

        var matches = graph.Nodes.Values
            .Where(n => n.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
        {
            Console.WriteLine($"No methods matched '{query}'.\n");
            continue;
        }

        MethodNode selected = matches[0];
        if (matches.Count > 1)
        {
            Console.WriteLine($"\nFound {matches.Count} matches:");
            for (int i = 0; i < Math.Min(matches.Count, 10); i++)
            {
                Console.WriteLine($"  [{i + 1}] {matches[i].Id}");
            }
            Console.Write("Select number (default 1): ");
            if (int.TryParse(Console.ReadLine(), out int choice) && choice >= 1 && choice <= matches.Count)
            {
                selected = matches[choice - 1];
            }
        }

        int contract = graph.GetTransitiveTokenCost(selected.Id, resolveInterfaces: false);
        int concrete = graph.GetTransitiveTokenCost(selected.Id, resolveInterfaces: true);

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"\nRoot: {selected.Id}");
        Console.WriteLine($"Contract Tokens: {contract} | Concrete DI Tokens: {concrete}\n");
        Console.ResetColor();

        string mermaid = graph.GenerateMermaidSequenceDiagram(selected.Id, resolveInterfaces: true);
        Console.WriteLine(mermaid);

        string outFile = $"sequence_{SanitizeFileName(selected.MethodName)}.mmd";
        await File.WriteAllTextAsync(outFile, mermaid);
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Saved Mermaid diagram to: {Path.GetFullPath(outFile)}\n");
        Console.ResetColor();
    }
}

static string SanitizeFileName(string name) =>
    string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

static async Task ShowProgressAsync(CancellationToken token)
{
    int counter = 0;
    string[] spinner = ["|", "/", "-", "\\"];
    Console.Write("Loading workspace & building symbol graph ");
    while (!token.IsCancellationRequested)
    {
        Console.Write($"\b{spinner[counter++ % spinner.Length]}");
        try 
        { 
            await Task.Delay(150, token);
        }
        catch (TaskCanceledException) 
        { 
            break; 
        }
    }
    Console.WriteLine("\b Done!");
}

public record MethodNode(
    string Id,
    string ContainingType,
    string MethodName,
    string FilePath,
    int TokenCount)
{
    public List<string> Calls { get; } = [];
    public HashSet<string> ImplementedBy { get; } = [];
}

public class SymbolGraph
{
    public Dictionary<string, MethodNode> Nodes { get; } = [];
    public int ProjectCount { get; set; }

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

            foreach (string calleeId in node.Calls.Distinct())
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

    public string GenerateMermaidSequenceDiagram(string rootId, bool resolveInterfaces = true)
    {
        var sb = new StringBuilder();
        sb.AppendLine("sequenceDiagram");
        sb.AppendLine("    autonumber");

        if (!Nodes.TryGetValue(rootId, out var rootNode))
            return sb.ToString();

        sb.AppendLine($"    Note over {rootNode.ContainingType}: Root: {rootNode.MethodName}() [{rootNode.TokenCount} direct tokens]");

        HashSet<string> activeStack = [];
        AppendSequenceCalls(rootNode, sb, activeStack, resolveInterfaces);

        return sb.ToString();
    }

    private void AppendSequenceCalls(
        MethodNode caller,
        StringBuilder sb,
        HashSet<string> activeStack,
        bool resolveInterfaces)
    {
        if (!activeStack.Add(caller.Id))
            return;

        // Preserve chronological call order from the method body
        foreach (string targetId in caller.Calls.Distinct())
        {
            if (!Nodes.TryGetValue(targetId, out var target))
                continue;

            sb.AppendLine($"    {caller.ContainingType}->>+{target.ContainingType}: {target.MethodName}() [{target.TokenCount} tok]");
            AppendSequenceCalls(target, sb, activeStack, resolveInterfaces);
            sb.AppendLine($"    {target.ContainingType}-->>-{caller.ContainingType}: return");

            // Expand concrete DI implementations if target is an interface/abstract method
            if (resolveInterfaces && target.ImplementedBy.Count > 0)
            {
                foreach (string implId in target.ImplementedBy)
                {
                    if (!Nodes.TryGetValue(implId, out var impl))
                        continue;

                    sb.AppendLine($"    {target.ContainingType}->>+{impl.ContainingType}: [DI] {impl.MethodName}() [{impl.TokenCount} tok]");
                    AppendSequenceCalls(impl, sb, activeStack, resolveInterfaces);
                    sb.AppendLine($"    {impl.ContainingType}-->>-{target.ContainingType}: return");
                }
            }
        }

        activeStack.Remove(caller.Id);
    }
}

public static class RoslynGraphBuilder
{
    static IConfiguration? Config = new ConfigurationBuilder()
        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
        .Build();

    private static bool? skipOnError;

    private static bool SkipOnErrorSetting
    {
        get
        {
            if (skipOnError.HasValue)
            {
                return skipOnError.Value;
            }

            if (Config is null)
            {
                skipOnError = false;
                return skipOnError.Value;
            }

            string? value = Config["walker:skipOnError"];

            if (bool.TryParse(value, out bool parsedValue))
            {
                skipOnError = parsedValue;
            }
            else
            {
                skipOnError = false;
            }

            return skipOnError.Value;
        }
    }

    public static async Task<SymbolGraph> BuildAsync(string path, Tokenizer tokenizer)
    {
        using var workspace = MSBuildWorkspace.Create();
        var graph = new SymbolGraph();
        var implementationCache = new Dictionary<string, List<string>>();

        IEnumerable<Project> projects;
        Solution solution;

        if (path.EndsWith(".sln", StringComparison.OrdinalIgnoreCase))
        {
            solution = await workspace.OpenSolutionAsync(path);
            projects = solution.Projects;
        }
        else
        {
            var project = await workspace.OpenProjectAsync(path);
            solution = project.Solution;
            projects = [project];
        }

        var projectList = projects.ToList();

        graph.ProjectCount = projectList.Count;

        Compilation? compilation = null;

        foreach (var project in projectList)
        {
            try
            {
                compilation = await project.GetCompilationAsync();

                if (compilation is null)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine($"Failed to compile project: {project.Name}");
                    Console.ResetColor();
                    continue;
                }

                if (SkipOnErrorSetting)
                {
                    var errors = compilation
                    .GetDiagnostics()
                    .Where(d => d.Severity == DiagnosticSeverity.Error);

                    if (errors.Any())
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"Project '{project.Name}' contains {errors.Count()} compilation error(s).");
                        Console.ResetColor();

                        foreach (var diagnostic in errors.Take(10))
                        {
                            Console.WriteLine($"  {diagnostic}");
                        }

                        if (errors.Count() > 10)
                        {
                            Console.WriteLine($"  ...and {errors.Count() - 10} more.");
                        }

                        // skip this project
                        continue;
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine(
                    $"Unable to compile project '{project.Name}': {ex.Message}... skiping.");
                Console.ResetColor();

                continue;
            }

            foreach (var document in project.Documents)
            {
                if (document.FilePath is null || document.FilePath.Contains(@"\obj"))
                    continue;

                var syntaxRoot = await document.GetSyntaxRootAsync();
                var semanticModel = await document.GetSemanticModelAsync();

                if (syntaxRoot is null || semanticModel is null)
                    continue;

                foreach (var methodSyntax in syntaxRoot.DescendantNodes().OfType<MethodDeclarationSyntax>())
                {
                    if (semanticModel.GetDeclaredSymbol(methodSyntax) is not IMethodSymbol methodSymbol)
                        continue;

                    var originalCaller = methodSymbol.OriginalDefinition;
                    string callerId = originalCaller.ToDisplayString();
                    int tokenCount = tokenizer.CountTokens(methodSyntax.ToFullString());

                    if (!graph.Nodes.TryGetValue(callerId, out var callerNode))
                    {
                        callerNode = new MethodNode(
                        callerId,
                        originalCaller.ContainingType?.Name ?? "Global",
                        originalCaller.Name,
                        document.FilePath,
                        tokenCount);
                        graph.Nodes[callerId] = callerNode;
                    }

                    // Resolve implementations if this declaration is an interface or abstract method
                    if (IsAbstractOrInterface(originalCaller))
                    {
                        var implIds = await GetImplementationIdsAsync(originalCaller, solution, implementationCache);
                        foreach (string implId in implIds)
                        {
                            callerNode.ImplementedBy.Add(implId);
                        }
                    }

                    // Walk invocations in chronological source order
                    var invocations = methodSyntax.DescendantNodes().OfType<InvocationExpressionSyntax>();
                    foreach (var invocation in invocations)
                    {
                        var symbolInfo = semanticModel.GetSymbolInfo(invocation);
                        var targetSymbol = symbolInfo.Symbol as IMethodSymbol
                        ?? symbolInfo.CandidateSymbols.OfType<IMethodSymbol>().FirstOrDefault();
                        if (targetSymbol is null || !targetSymbol.Locations.Any(l => l.IsInSource))
                            continue;
                        string targetId = targetSymbol.OriginalDefinition.ToDisplayString();
                        callerNode.Calls.Add(targetId);
                    }
                }
            }
        }
        return graph;
    }

    private static bool IsAbstractOrInterface(IMethodSymbol symbol) =>
        symbol.ContainingType?.TypeKind == TypeKind.Interface || symbol.IsAbstract;

    private static async Task<List<string>> GetImplementationIdsAsync(IMethodSymbol symbol, Solution solution, Dictionary<string, List<string>> cache)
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