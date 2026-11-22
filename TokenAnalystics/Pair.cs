namespace TokenAnalystics;


internal class Pair
{
    public string TestTitle { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
    public string OriginalDescriptor { get; set; } = string.Empty;
    public string ComparedToDescriptor { get; set; } = string.Empty;
    public string Original { get; set; } = string.Empty;
    public string Optimized { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
}


internal class Data
{
    public List<Pair> Pairs { get; set; } = new List<Pair>();

    public static IEnumerable<Pair> LoadTests()
    {
        return new List<Pair>
        {
            new Pair
            {
                TestTitle = "Traditional Class vs Primary Constructor",
                OriginalDescriptor = "Traditional Class",
                ComparedToDescriptor = "Primary Constructor",
                Original = @"
using Microsoft.Extensions.Logging;

public class OrderProcessingService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IPaymentGateway _paymentGateway;
    private readonly INotificationService _notificationService;
    private readonly IInventoryClient _inventoryClient;
    private readonly ILogger<OrderProcessingService> _logger;

    public OrderProcessingService(
        IOrderRepository orderRepository,
        IPaymentGateway paymentGateway,
        INotificationService notificationService,
        IInventoryClient inventoryClient,
        ILogger<OrderProcessingService> logger)
    {
        _orderRepository = orderRepository;
        _paymentGateway = paymentGateway;
        _notificationService = notificationService;
        _inventoryClient = inventoryClient;
        _logger = logger;
    }

    public void ProcessOrder(int orderId)
    {
        _logger.LogInformation(""Processing order {OrderId}"", orderId);
    }
}",
                Optimized = @"
using Microsoft.Extensions.Logging;

public class OrderProcessingService(
    IOrderRepository orderRepository,
    IPaymentGateway paymentGateway,
    INotificationService notificationService,
    IInventoryClient inventoryClient,
    ILogger<OrderProcessingService> logger)
{
    public void ProcessOrder(int orderId)
    {
        logger.LogInformation(""Processing order {OrderId}"", orderId);
    }   
}
"
            },
            new Pair
            {
                TestTitle = "Traditional Comments vs No Comments",
                OriginalDescriptor = "Commented Function",
                ComparedToDescriptor = "Not Commented",
                Original = @"namespace System.Collections
{
    // Base interface for all enumerators, providing a simple approach
    // to iterating over a collection.
    public interface IEnumerator
    {
        // Advances the enumerator to the next element of the enumeration and
        // returns a boolean indicating whether an element is available. Upon
        // creation, an enumerator is conceptually positioned before the first
        // element of the enumeration, and the first call to MoveNext
        // brings the first element of the enumeration into view.
        //
        bool MoveNext();

        // Returns the current element of the enumeration. The returned value is
        // undefined before the first call to MoveNext and following a
        // call to MoveNext that returned false. Multiple calls to
        // GetCurrent with no intervening calls to MoveNext
        // will return the same object.
        //

#nullable disable // explicitly leaving Current as ""oblivious"" to avoid spurious warnings in foreach over non-generic enumerables
        object Current
#nullable restore
        {
            get;
        }

        // Resets the enumerator to the beginning of the enumeration, starting over.
        // The preferred behavior for Reset is to return the exact same enumeration.
        // This means if you modify the underlying collection then call Reset, your
        // IEnumerator will be invalid, just as it would have been if you had called
        // MoveNext or Current.
        //
        void Reset();
    }
}",
                Optimized = @"namespace System.Collections
{
    public interface IEnumerator
    {
        bool MoveNext();

#nullable disable // explicitly leaving Current as ""oblivious"" to avoid spurious warnings in foreach over non-generic enumerables
        object Current
#nullable restore
        {
            get;
        }
        void Reset();
    }
}"
            },
            new Pair
            {
                TestTitle = "Typographic Semantics",
                Explanation = "Instead of using comments to explain what a variable or object represents, use C#’s strongly typed system to make the code inherently unambiguous to the LLM.",
                OriginalDescriptor = "Variable Without Semantics",
                ComparedToDescriptor = "Strongly Typed Structure",
                Original = @"
// Represents a customer identifier that must match our internal regular expression format
// and cannot be negative.
public string CustId { get; set; }
",
                Optimized = @"
public CustomerId Id { get; set; }
"
            },
            new Pair
            {
                TestTitle = "Advanced Pattern Matching (C# 9+) vs. Safe Casting Boilerplate",
                Explanation = "Checking types, assigning null-safe variables, and running logical checks traditionally creates massive nested blocks of structural code.",
                OriginalDescriptor = "Traditional Safe Cast & Check",
                ComparedToDescriptor = "Modern Switch Expression & Type Pattern",
                Original = @"public decimal GetDiscount(object customer) {
                                    var vip = customer as VipCustomer;
                                    if (vip != null && vip.YearsRegistered > 5) {
                                        return 0.20m;
                                    }
                                    return 0.05m;
                                }",
                Optimized = @"public decimal GetDiscount(object customer) => customer switch {
                                    VipCustomer v when v.YearsRegistered > 5 => 0.20m,
                                    _ => 0.05m
                                };"
            },
            new Pair
            {
                TestTitle = "Null-Coalescing Assignment (C# 8+) vs. Traditional Null Check",
                Explanation = "Instead of checking for null and then assigning a value, you can use the null-coalescing assignment operator to simplify the code.",
                OriginalDescriptor = "Traditional Null Check",
                ComparedToDescriptor = "Null-Coalescing Assignment",
                Original = @"if (myList == null) {
        myList = new List<int>();
    }",
                Optimized = @"myList ??= new List<int>();"
            },
            new Pair
            {
                TestTitle = "Using Declaration (C# 8+) vs. Traditional Using Statement",
                Explanation = "Instead of wrapping a disposable resource in a using statement, you can use a using declaration to automatically dispose of the resource at the end of the scope.",
                OriginalDescriptor = "Traditional Using Statement",
                ComparedToDescriptor = "Using Declaration",
                Original = @"using (var stream = new FileStream(filePath, FileMode.Open)) {
        };",
                Optimized = @"using var stream = new FileStream(filePath, FileMode.Open);"
            },
            new Pair
            {
                TestTitle = "Switch Expressions (C# 8+) vs. Traditional Switch Statement",
                Explanation = "Instead of using a traditional switch statement, you can use a switch expression to make the code more concise and expressive.",
                OriginalDescriptor = "Traditional Switch Statement",
                ComparedToDescriptor = "Switch Expression",
                Original = @"private static string GetSummaryClassicSwitch(int temperatureC)
{
    switch (temperatureC)
    {
        case int temperature when temperature <= 0:
            return ""Freezing"";

        case int temperature when temperature <= 10:
            return ""Bracing"";

        case int temperature when temperature <= 20:
            return ""Chilly"";

        case int temperature when temperature <= 25:
            return ""Mild"";

        case int temperature when temperature <= 30:
            return ""Warm"";

        case int temperature when temperature <= 40:
            return ""Hot"";

        default:
            return ""Scorching"";
    }
}
",
                Optimized = @"private static string GetSummarySwitchExpression(int temperatureC)
{
    return temperatureC switch
    {
        <= 0 => ""Freezing"",
        <= 10 => ""Bracing"",
        <= 20 => ""Chilly"",
        <= 25 => ""Mild"",
        <= 30 => ""Warm"",
        <= 40 => ""Hot"",
        _ => ""Scorching""
    };
}"
            },
            new Pair
            {
                TestTitle = "Switch Expressions (C# 8+) vs. Traditional if-else Statement",
                Explanation = "Instead of using a traditional if-else statement, you can use a switch expression to make the code more concise and expressive.",
                OriginalDescriptor = "Traditional if-else Statement",
                ComparedToDescriptor = "Switch Expression",
                Original = @"private static string GetSummaryIfElse(int temperatureC)
{
    if (temperatureC <= 0)
    {
        return ""Freezing"";
    }

    if (temperatureC <= 10)
    {
        return ""Bracing"";
    }

    if (temperatureC <= 20)
    {
        return ""Chilly"";
    }

    if (temperatureC <= 25)
    {
        return ""Mild"";
    }

    if (temperatureC <= 30)
    {
        return ""Warm"";
    }

    if (temperatureC <= 40)
    {
        return ""Hot"";
    }

    return ""Scorching"";
}",
                                Optimized = @"private static string GetSummarySwitchExpression(int temperatureC)
{
    return temperatureC switch
    {
        <= 0 => ""Freezing"",
        <= 10 => ""Bracing"",
        <= 20 => ""Chilly"",
        <= 25 => ""Mild"",
        <= 30 => ""Warm"",
        <= 40 => ""Hot"",
        _ => ""Scorching""
    };
}"
            }
        };
    }
}