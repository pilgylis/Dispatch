var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres", port: 5432)
    .WithLifetime(ContainerLifetime.Persistent)
    .AddDatabase("asyncjobs");

var rabbitmqUser = builder.AddParameter("rabbitmq-user", "dispatch");
var rabbitmqPassword = builder.AddParameter("rabbitmq-password", "dispatch", secret: true);

var rabbitmq = builder.AddRabbitMQ("rabbitmq", userName: rabbitmqUser, password: rabbitmqPassword, port: 5672)
    .WithImage("library/rabbitmq", "4-management")
    .WithImageRegistry("docker.io")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithBindMount("./RabbitMQ/rabbitmq-definitions.json", "/etc/rabbitmq/definitions.json", isReadOnly: true)
    .WithBindMount("./RabbitMQ/rabbitmq-load-definitions.conf", "/etc/rabbitmq/conf.d/20-load-definitions.conf", isReadOnly: true);

var api = builder.AddProject<Projects.Dispatch_Api>("api")
    .WithReference(postgres)
    .WithReference(rabbitmq)
    .WaitFor(postgres)
    .WaitFor(rabbitmq);

var scheduler = builder.AddProject<Projects.Dispatch_Scheduler>("scheduler")
    .WithReference(postgres)
    .WithReference(rabbitmq)
    .WaitFor(api);

var worker = builder.AddProject<Projects.Dispatch_Worker>("worker")
    .WithReference(postgres)
    .WithReference(rabbitmq)
    .WaitFor(api);

builder.AddJavaScriptApp("frontend", "../../Dispatch.Frontend", "start")
    .WithReference(api);

builder.Build().Run();
