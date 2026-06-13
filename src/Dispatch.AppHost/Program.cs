var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .AddDatabase("asyncjobs");

var rabbitmq = builder.AddRabbitMQ("rabbitmq");

var api = builder.AddProject<Projects.Dispatch_Api>("api")
    .WithReference(postgres)
    .WithReference(rabbitmq)
    .WaitFor(postgres)
    .WaitFor(rabbitmq);

var scheduler = builder.AddProject<Projects.Dispatch_Scheduler>("scheduler")
    .WithReference(postgres)
    .WithReference(rabbitmq)
    .WaitFor(postgres)
    .WaitFor(rabbitmq);

var worker = builder.AddProject<Projects.Dispatch_Worker>("worker")
    .WithReference(postgres)
    .WithReference(rabbitmq)
    .WaitFor(postgres)
    .WaitFor(rabbitmq);

builder.AddJavaScriptApp("frontend", "../../Dispatch.Frontend", "start")
    .WithReference(api)
    .WithHttpEndpoint(port: 4200, env: "PORT")
    .WithExternalHttpEndpoints();

builder.Build().Run();
