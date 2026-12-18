
using CommBank.Models;
using CommBank.Services;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// Controllers and Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Load Secrets.json
builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("Secrets.json", optional: true, reloadOnChange: true);

// Load .env file
var envFile = Path.Combine(builder.Environment.ContentRootPath, ".env");

if (File.Exists(envFile))
{
    var envSettings = new Dictionary<string, string?>();

    foreach (var line in File.ReadLines(envFile))
    {
        var trimmedLine = line.Trim();

        if (string.IsNullOrWhiteSpace(trimmedLine) ||
            trimmedLine.StartsWith('#'))
        {
            continue;
        }

        var separatorIndex = trimmedLine.IndexOf('=');

        if (separatorIndex <= 0)
        {
            continue;
        }

        var key = trimmedLine[..separatorIndex].Trim();
        var value = trimmedLine[(separatorIndex + 1)..].Trim();

        if (value.Length >= 2 &&
            ((value[0] == '"' && value[^1] == '"') ||
             (value[0] == '\'' && value[^1] == '\'')))
        {
            value = value[1..^1];
        }

        if (key == "ConnectionStrings__CommBank")
        {
            envSettings["ConnectionStrings:CommBank"] = value;
        }
    }

    builder.Configuration.AddInMemoryCollection(envSettings);
}

// Load environment variables
builder.Configuration.AddEnvironmentVariables();

// Get MongoDB connection string
var connectionString = builder.Configuration
    .GetConnectionString("CommBank");

// Validate connection string
if (string.IsNullOrWhiteSpace(connectionString) ||
    connectionString == "{CONNECTION_STRING}" ||
    connectionString.Contains("{CONNECTION_STRING}"))
{
    throw new InvalidOperationException(
        "MongoDB connection string is missing or contains a placeholder. " +
        "Check Secrets.json, .env, or environment variables."
    );
}

// Connect to MongoDB
var mongoClient = new MongoClient(connectionString);
var mongoDatabase = mongoClient.GetDatabase("CommBank");

// Register services
IAccountsService accountsService = new AccountsService(mongoDatabase);
IAuthService authService = new AuthService(mongoDatabase);
IGoalsService goalsService = new GoalsService(mongoDatabase);
ITagsService tagsService = new TagsService(mongoDatabase);
ITransactionsService transactionsService = new TransactionsService(mongoDatabase);
IUsersService usersService = new UsersService(mongoDatabase);

builder.Services.AddSingleton(accountsService);
builder.Services.AddSingleton(authService);
builder.Services.AddSingleton(goalsService);
builder.Services.AddSingleton(tagsService);
builder.Services.AddSingleton(transactionsService);
builder.Services.AddSingleton(usersService);

// CORS
builder.Services.AddCors();

var app = builder.Build();

// Middleware
app.UseCors(cors => cors
    .AllowAnyOrigin()
    .AllowAnyMethod()
    .AllowAnyHeader());

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();
