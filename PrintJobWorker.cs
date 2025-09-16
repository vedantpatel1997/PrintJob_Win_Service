using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Drawing.Printing;
using Azure.Messaging.ServiceBus;
using System.Drawing;

namespace PrintJob_Service
{
    public class PrintJobWorker : IHostedService
    {
        private readonly ServiceBusProcessor _processor;
        private readonly ILogger<PrintJobWorker> _logger;
        private readonly string _printerName;

        public PrintJobWorker(ServiceBusProcessor processor, ILogger<PrintJobWorker> logger, IConfiguration config)
        {
            _processor = processor;
            _logger = logger;
            _printerName = config["Printer:Name"]!;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _processor.ProcessMessageAsync += ProcessMessageAsync;
            _processor.ProcessErrorAsync += ProcessErrorAsync;

            await _processor.StartProcessingAsync(cancellationToken);
            _logger.LogInformation("PrintJobWorker started listening to the Service Bus queue.");
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            await _processor.StopProcessingAsync(cancellationToken);
            _logger.LogInformation("PrintJobWorker stopped.");
        }

        private async Task ProcessMessageAsync(ProcessMessageEventArgs args)
        {
            var json = args.Message.Body.ToString();
            var job = JsonSerializer.Deserialize<PrintJobMessageDto>(json)!;

            try
            {
                PrintToThermalPrinter(job.PrintBody);
                await args.CompleteMessageAsync(args.Message);
                _logger.LogInformation("Printed JobId: {JobId}", job.JobId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to print JobId: {JobId}", job.JobId);
                await args.AbandonMessageAsync(args.Message);
            }
        }

        private Task ProcessErrorAsync(ProcessErrorEventArgs args)
        {
            _logger.LogError(args.Exception, "Service Bus error");
            return Task.CompletedTask;
        }

        private void PrintToThermalPrinter(string text)
        {
            // Option 1: Windows Print Spooler
            using var printDoc = new PrintDocument();
            printDoc.PrinterSettings.PrinterName = _printerName;

            printDoc.PrintPage += (sender, e) =>
            {
                e.Graphics.DrawString(text, new Font("Arial", 10), Brushes.Black, new PointF(0, 0));
            };

            printDoc.Print();

            // Option 2 (optional): ESC/POS raw printing
            // var rawBytes = System.Text.Encoding.ASCII.GetBytes(text + "\n\n\x1B\x69"); // \x1B\x69 = cut
            // using var usbPrinter = new System.IO.FileStream(@"\\.\COM3", System.IO.FileMode.Open);
            // usbPrinter.Write(rawBytes, 0, rawBytes.Length);
        }
    }
}
