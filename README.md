# Roslyn File Walker #

A Roslyn-based source code analyzer that builds a method call graph from a C# solution or project, calculates transitive token costs, resolves dependency injection implementations, and generates Mermaid sequence diagrams.

The tool was originally developed to support TEM (Token Economy Management) investigations by making code dependencies visible and measurable.

## Features ##
Parse .sln and .csproj files using Roslyn.
Build a graph of method-to-method dependencies.
Count tokens for each method using the GPT-4o tokenizer.
Calculate:
Direct token cost
Transitive token cost
Dependency Injection (DI) expansion cost
Resolve interface and abstract method implementations.
Generate Mermaid sequence diagrams from any selected method.
Visualize hidden dependency chains introduced by DI.
Analyze multi-project solutions.

## Why? ##

Modern applications often appear simple at the API or service-contract level while hiding significant dependency expansion beneath interfaces and dependency injection.

This tool helps answer questions such as:

- Why is a request consuming more tokens than expected?
- Which methods contribute most to context size?
- How much expansion occurs when concrete implementations are considered?
- What is the actual execution path behind an interface call?

## Configuration ##

Create an appsettings.json file:\
{\
      "walker": {\
        "assembly": "RoslynFileWalker",\
        "class": "RoslynFileWalker.Walker",\
        "skipOnError": false\
      }\
}

### Settings ###
Setting	DescriptionskipOnError	If true, projects containing compilation errors will be skipped. If false, the analyzer attempts to continue processing.
assembly	Reserved for walker discovery/loading.
class	Reserved for walker discovery/loading.

## Requirements ##
.NET 8 or later
MSBuild
Visual Studio Build Tools (or Visual Studio)
Access to the source code being analyzed

NuGet dependencies include:

Microsoft.Build.Locator\
Microsoft.CodeAnalysis\
Microsoft.CodeAnalysis.CSharp\
Microsoft.CodeAnalysis.MSBuild\
Microsoft.CodeAnalysis.Workspaces\
Microsoft.CodeAnalysis.FindSymbols\
Microsoft.ML.Tokenizers\
Microsoft.Extensions.Configuration\

## Usage ##

Run the application:

dotnet run


The program will prompt for a solution or project file:

Enter path to .sln or .csproj (or 'exit'):


Example:

C:\src\MyApplication\MyApplication.sln


After indexing completes, the analyzer displays the methods with the highest transitive token cost.

Example:

MyNamespace.OrderService.ProcessOrder()

  Direct Tokens:              175
  Transitive (Contract-Only): 950
  Transitive (Concrete DI):   3220 (+2270 via implementations)

## Token Cost Analysis ##

Two dependency models are calculated:

### Contract-Only ###

Counts dependencies exactly as declared.

Controller
   -> IService

### Concrete DI Expansion ###

Traverses all known implementations.

Controller
   -> IService
        -> SqlService
        -> CacheService
        -> LoggingDecorator


This often reveals substantial hidden expansion caused by dependency injection.

## Sequence Diagram Generation ##

After indexing, enter a method name:

ProcessOrder


If multiple matches are found, the tool presents a selection list.

The generated Mermaid diagram is written to:

sequence_ProcessOrder.mmd


Example output:

sequenceDiagram
    autonumber

    Controller->>+OrderService: ProcessOrder()
    OrderService->>+Repository: Save()
    Repository-->>-OrderService: return
    OrderService-->>-Controller: return

It looks like this:

<img width="4032" height="2221" alt="image" src="https://github.com/user-attachments/assets/3a9dcb5f-7c4b-4777-9bf8-3d5e3e8652d7" />

The diagram includes:

Chronological call ordering
Return messages
Dependency injection expansions
Token counts per call

## How It Works ##
### 1. Workspace Loading ###

The tool loads a solution or project using:

MSBuildWorkspace

### 2. Symbol Discovery ###

Roslyn discovers:

Methods
Types
Interfaces
Abstract members
Invocation relationships

### 3. Token Counting ###

Each method body is tokenized using:

TiktokenTokenizer.CreateForModel("gpt-4o")


This produces a token count that approximates the cost of including that method in an LLM context window.

### 4. Dependency Expansion ###

The graph is traversed recursively.

When enabled, interface and abstract methods are expanded through:

SymbolFinder.FindImplementationsAsync(...)

### 5. Graph Analysis ###

The analyzer computes a transitive closure over the call graph and sums token costs across reachable nodes.

## Typical Use Cases ##
### Large Language Model Context Analysis ###

Understand how much source code may be pulled into an AI context when reasoning about a method.

### Dependency Injection Audits###

Reveal hidden complexity introduced by service abstractions.

### Architecture Reviews ###

Identify methods with unexpectedly large dependency surfaces.

### Refactoring Candidates ###

Find methods that accumulate excessive transitive cost and may benefit from decomposition.

### TEM Research ###

Support Token Economy Management investigations by quantifying architectural amplification effects.

## Limitations ##
Only source-available methods are analyzed.
External libraries are not expanded.
Dynamic invocation patterns are not resolved.
Reflection-based dispatch is not detected.
Results depend on successful Roslyn compilation.

## Output Philosophy ##

The goal of this tool is not to measure runtime performance. It was originally created to analyze tokens entering a context-window of AI. 

It measures architectural expansion: how much source code becomes reachable when a method is selected as the root of analysis.

A small method can have a very large transitive footprint. In TEM investigations, these hidden expansions often matter more than the size of the method itself.

## License ##

MIT License

## Acknowledgements ##

Built on top of the Roslyn compiler platform and inspired by investigations into Token Economy Management (TEM), dependency injection visibility, and source-level architectural analysis.
