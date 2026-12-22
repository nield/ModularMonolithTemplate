using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

const string baseContainerName = "modularmonolithtemplate";

var builder = DistributedApplication.CreateBuilder(args);

var rabbit = builder.AddRabbitMQ("RabbitMq")
    .WithManagementPlugin(8001)
    .WithContainerName($"{baseContainerName}-rabbit")
    .WithLifetime(ContainerLifetime.Persistent);

var seq = builder.AddSeq("Seq", 8002)
    .WithContainerName($"{baseContainerName}-seq")
    .WithLifetime(ContainerLifetime.Persistent);

var redis = builder.AddRedis("Redis", 8004)
    .WithContainerName($"{baseContainerName}-redis")
    .WithLifetime(ContainerLifetime.Persistent);

var sqlPassword = builder.AddParameter("sqlPassword", secret: true);
var database = builder.AddSqlServer("Sql", sqlPassword, 8003)
    .WithLifetime(ContainerLifetime.Persistent)
    .WithContainerName($"{baseContainerName}-sql")
    .AddDatabase("SqlDatabase", "templateDb");

 builder.AddDotnetProject($"{baseContainerName}-api", "../ModularMonolithTemplate.Api/ModularMonolithTemplate.Api.csproj")
     .WithReference(database)
     .WaitFor(database)
     .WithReference(redis)
     .WaitFor(redis)
     .WithReference(rabbit)
     .WaitFor(rabbit)
     .WaitFor(seq)
     .WithEnvironment("SEQ_SERVER_URL", "http://localhost:8002")
     .WithUrls(context =>
     {
         foreach (var url in context.Urls)
         {
             url.DisplayLocation = UrlDisplayLocation.DetailsOnly;
         }

         context.Urls.Add(new ResourceUrlAnnotation
         {
             DisplayText = "Swagger UI",
             Url = "/swagger",
             Endpoint = context.GetEndpoint("https") is { Exists: true } https
                 ? https
                 : context.GetEndpoint("http")
         });
     });

await builder.Build().RunAsync();
