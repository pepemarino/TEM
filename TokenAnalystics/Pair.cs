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
            },
            new Pair
            {
                TestTitle = "Sequence Call Token Discrete Count",
                Explanation = "Follows a sequence call and tokens are counted",
                OriginalDescriptor = "Token Count",
                Original = @"        public async Task InitializeAsync()
                {
                    if (JobPostId <= 0)
                    {
                        _logger.LogWarning(InitializeAsync called with invalid JobPostId: {JobPostId}, JobPostId);
return;            }            try            {                                   IsProcessing = true;                ResponseMessage = string.Empty;                var jobPost = await _jobPostService.GetJobPostByIdAsync(JobPostId);                if (jobPost == null)                {                    _logger.LogWarning(Job post not found for JobPostId: {JobPostId}, JobPostId);                    ResponseMessage = Job post not found.;                    return;                }                var userId = await _identityService.GetUserIdAsync();                if (userId == null)                {                    _logger.LogWarning(User not authenticated for JobPostId: {JobPostId}, JobPostId);                    ResponseMessage = User not authenticated.;                    return;                }                var usrSettings = await _userSettings.GetUserSettingAsync(userId);                if (usrSettings == null)                {                    _logger.LogWarning(User settings not found for UserId: {UserId}, userId);                    ResponseMessage = User settings not found.;                    return;                }                IsGuidedTutorModeEnabled = usrSettings.UseTutorMode;                CompanyName = jobPost.Company ?? string.Empty;                JobTitle = jobPost.Title ?? string.Empty;                JobDescription = jobPost.Description ?? No job description provided. Interview not available.;                IsJobDescriptionAvailable = !string.IsNullOrEmpty(jobPost.Description);                if (!IsJobDescriptionAvailable)                 {                    _logger.LogWarning(Job post has no description for JobPostId: {JobPostId}, JobPostId);                    return;                }                var response = await _llmInterviewService.GetInterviewerAnalysisAsync(                    new UserJobApplicantDTO                    {                        JobDescription = JobDescription,                        UserAnswer = string.Empty,                        QuestionTopic = string.Empty,                        History = History,                        IsInterviewCompleted = false,                        WeakAreas = WeakAreas,                        CoveredTopics = CoveredTopics,                        UserId = await _identityService.GetUserIdAsync()                    }, InterviewPrompt);                if (response?.AgentQuestion == null)                {                    _logger.LogError(LLM response missing AgentQuestion for JobPostId: {JobPostId}, JobPostId);                    throw new InvalidOperationException(LLM response missing AgentQuestion);                }                InterviewAgentQuestion = response.AgentQuestion;                QuestionTopic = response.QuestionTopic;                CoveredTopics = response.CoveredTopics;                _logger.LogInformation(Interview initialized for JobPostId: {JobPostId}, Company: {CompanyName}, Title: {JobTitle},                    JobPostId, CompanyName, JobTitle);            }            catch (Exception ex)            {                _logger.LogError(ex, Error initializing interview for JobPostId: {JobPostId}, JobPostId);                ResponseMessage = An error occurred while loading the job post. Please try again.;            }            finally            {                OnRequestUIUpdate?.Invoke();                IsProcessing = false;            }        } \t\t\t\tpublic async Task<InterviewerLLMDTO> GetInterviewerAnalysisAsync(UserJobApplicantDTO userDTO, string prompt)        {            var canAnalyse = await _llmManager.IsAvailableAsync(userDTO.UserId);            if (!canAnalyse)            {                var message = $LLM analysis is not available for user {userDTO.UserId}.;                _logger.LogError({message}: Model {_llmModel}, Version {_version}, message, _llmModel, _version);                throw new InvalidOperationException(message);            }            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_timeout));            try            {                return await Analize(userDTO, prompt, cts.Token);            }            catch (OperationCanceledException)            {                var message = $Interview Agent Error for {userDTO.UserId}.;                _logger.LogError({message}: Model {_llmModel}, Version {_version}, message, _llmModel, _version);                throw new OperationCanceledException(message);            }        }         public async Task<bool> IsAvailableAsync(string? userId = null)        {            var isPrivateKeyAvailable = await UserHasValidPrivateKeyAsync(userId);            if (isPrivateKeyAvailable)            {                return true;            }            await using var scope = _scopeFactory.CreateAsyncScope();            var llmProvider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();            return llmProvider.IsAvailable;        }\t\t\t\tpublic async Task<bool> UserHasValidPrivateKeyAsync(string? userId)\t\t{\t\t\tvar user = await GetUserAsync(userId);\t\t\tif (user is null)\t\t\t{\t\t\t\treturn false;\t\t\t}\t\t\treturn !string.IsNullOrEmpty(user.CipherText) &&\t\t\t\t   !string.IsNullOrEmpty(user.Nonce) &&\t\t\t\t   !string.IsNullOrEmpty(user.Tag) &&\t\t\t\t   !string.IsNullOrEmpty(user.LLModel);\t\t}\t\tprivate async Task<JobBankUser?> GetUserAsync(string? userId)        {            await using var scope = _scopeFactory.CreateAsyncScope();            if (!string.IsNullOrEmpty(userId))            {                var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();                return await userRepository.GetUserByIdAsync(userId);            }            var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();            return await identityService.GetCurrentUserDetailsAsync();        }        public async Task<JobBankUser?> GetCurrentUserDetailsAsync()        {            var userId = await GetUserIdAsync();            if (userId == null)                return null;            return await _userManager.FindByIdAsync(userId);        }\t        public bool IsAvailable =>            _prompService.LLMEnabled &&            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(_prompService.ApiKeyName));\t\t        private async Task<InterviewerLLMDTO> Analize(UserJobApplicantDTO userDTO, string prompt, CancellationToken token)        {            var jsonUserDTO = JsonSerializer.Serialize(userDTO);            var options = new ChatCompletionOptions            {                ResponseFormat = ChatResponseFormat.CreateJsonObjectFormat(),                Temperature = DefaultTemperature            };            var messages = new List<OpenAI.Chat.ChatMessage>            {                new SystemChatMessage(prompt),                new UserChatMessage(jsonUserDTO)            };            var targetModel = await GetTargetModelAsync(userDTO.UserId) ?? throw new InvalidOperationException(No suitable LLM model found for the user.);            var chatClient = new ChatClient(apiKey: targetModel.ApiKey, model: targetModel.LLModel);            ChatCompletion completion = await chatClient.CompleteChatAsync(messages, options, token);            string rawText = string.Concat(completion.Content.Select(c => c.Text));                        InterviewerLLMDTO? interviewerResponse;            try            {                interviewerResponse = JsonSerializer.Deserialize<InterviewerLLMDTO>(rawText);            }            catch (JsonException ex)            {                _logger.LogError(ex, Invalid JSON response from LLM for user {UserId}, userDTO.UserId);                throw new InvalidOperationException(LLM returned invalid JSON for InterviewerLLMDTO., ex);            }            if (interviewerResponse == null)            {                _logger.LogError(Failed to deserialize LLM response for user {UserId}, userDTO.UserId);                throw new InvalidOperationException(LLM returned null or empty response structure.);            }            _logger.LogInformation(Interview analysis completed for user {UserId}, Topic: {Topic},                 userDTO.UserId, interviewerResponse.QuestionTopic);            if (interviewerResponse.Evaluation != null)            {                interviewerResponse.Evaluation.UserId = userDTO.UserId;            }            return interviewerResponse;        }    \t\t\tprotected async Task<TargetModelDTO> GetTargetModelAsync(string? userId = null)\t\t{\t\t\treturn await _llmManager.GetTargetModelAsync(userId);\t\t}        public async Task<TargetModelDTO?> GetTargetModelAsync(string? userId = null)        {                        await using var scope = _scopeFactory.CreateAsyncScope();            var prompService = scope.ServiceProvider.GetRequiredService<PrompService>();            var user = await GetUserAsync(userId);            if (user is not null && IsUserKey(user))            {                var systemKey = prompService.APIKeyEncryptionKayName;                if (string.IsNullOrEmpty(systemKey))                {                    throw new InvalidOperationException(User CipherText exists but no master key is configured.);                }                var masterKey = ApiKeyEncryptor.GetMasterKey(systemKey);                try                {                    return new TargetModelDTO                    {                        ApiKey = ApiKeyEncryptor.Decrypt(user.CipherText, user.Nonce, user.Tag, masterKey),                        LLModel = user.LLModel,                        UserId = user.Id,                        Version = user.Version                    };                }                catch (CryptographicException)                {                    return null;                }            }            var apiKey = scope.ServiceProvider.GetRequiredService<ILLMProvider>().GetApiKey();            return new TargetModelDTO            {                ApiKey = apiKey,                LLModel = prompService.LLMModel,                UserId = user?.Id ?? string.Empty,                Version = DefaultVersion            };        }\t\tprivate async Task<JobBankUser?> GetUserAsync(string? userId)        {            await using var scope = _scopeFactory.CreateAsyncScope();            if (!string.IsNullOrEmpty(userId))            {                var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();                return await userRepository.GetUserByIdAsync(userId);            }            var identityService = scope.ServiceProvider.GetRequiredService<IIdentityService>();            return await identityService.GetCurrentUserDetailsAsync();        }"
            }
        };
    }
}