using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Renci.SshNet;
using System.IO;

namespace Hexagon_BankSFTP_IntegrationFunctionAPP.Functions;

public class PutFiles
{
    private readonly ILogger<PutFiles> _logger;

    public PutFiles(ILogger<PutFiles> logger)
    {
        _logger = logger;
    }

    [Function("PutFiles")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
    {
        _logger.LogInformation("C# HTTP trigger function processed a request.");
        _logger.LogInformation($"SFTP file moving function request processing started..{DateTime.UtcNow.ToString("dd-MM-yyyy")}");
        string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        dynamic? data = JsonConvert.DeserializeObject(requestBody);
        _logger.LogInformation("request body deserealization...");

        string? base64file = data?.fileBase64;
        string? filename = data?.fileNameWithExtension;
        string? host = data?.hostName;
        int port = data?.port;
        string? username = data?.username;
        string? password = data?.password;
        string? remotePath = data?.remotePath;

        if (string.IsNullOrWhiteSpace(base64file) || string.IsNullOrWhiteSpace(filename) ||
           string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username) ||
           string.IsNullOrWhiteSpace(password) ||  string.IsNullOrWhiteSpace(remotePath))
        {
            throw new ArgumentException("request parameters missing...");
        }
       
        try
        {
            var filestream = new MemoryStream(Convert.FromBase64String(base64file));
            _logger.LogInformation("Establishing connection to sftp server..");
            using SftpClient client = new SftpClient(host, port, username, password);
            client.Connect();
            _logger.LogInformation("Connection successful..");
            if (client.Exists(remotePath))
            {
                client.UploadFile(filestream, remotePath + "/" + filename);
                _logger.LogInformation("Successfully uploaded file to sftp..");
            }
            client.Disconnect();
            _logger.LogInformation("Connection closed...");
            client.Dispose();
            _logger.LogInformation($"SFTP file moving function request processing ended..{DateTime.UtcNow.ToString("dd-MM-yyyy")}");
            return new OkObjectResult($"File successfully uploaded at {remotePath + "/" + filename}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error occured:{ex.Message}");
            throw new Exception(ex.ToString());
        }
    }
}