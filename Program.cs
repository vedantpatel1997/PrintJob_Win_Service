using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PrintJob_Service;

var builder = Host.CreateApplicationBuilder(args);

// Configuration
var config = builder.Configuration;
var fqNamespace = config["ServiceBus:FullyQualifiedNamespace"];
var queueName = config["ServiceBus:QueueName"];

// Service Bus client
var serviceBusClient = new ServiceBusClient(fqNamespace, new DefaultAzureCredential());
builder.Services.AddSingleton(serviceBusClient);

// Service Bus Processor
builder.Services.AddSingleton(sp =>
{
    var client = sp.GetRequiredService<ServiceBusClient>();
    return client.CreateProcessor(queueName, new ServiceBusProcessorOptions
    {
        AutoCompleteMessages = false,
        MaxConcurrentCalls = 1
    });
});

// Hosted service
builder.Services.AddHostedService<PrintJobWorker>();

var app = builder.Build();
await app.RunAsync();
