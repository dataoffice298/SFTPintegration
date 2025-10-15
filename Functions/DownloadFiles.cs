using Hexagon_BankSFTP_IntegrationFunctionAPP.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Renci.SshNet;
using System.Linq;

namespace Hexagon_BankSFTP_IntegrationFunctionAPP.Functions;

public class DownloadFiles
{
    private readonly ILogger<DownloadFiles> _logger;

    public DownloadFiles(ILogger<DownloadFiles> logger)
    {
        _logger = logger;
    }

    [Function("DownloadFiles")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
    {
        _logger.LogInformation("C# HTTP trigger function processed a request.");
        _logger.LogInformation($"SFTP downloding file(s) function request processing started..{DateTime.UtcNow.ToString("dd-MM-yyyy")}");
        string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
        dynamic? data = JsonConvert.DeserializeObject(requestBody);
        _logger.LogInformation("request body deserealization...");

        string? host = data?.hostName;
        int port = data?.port;
        string? username = data?.username;
        string? password = data?.password;
        string? remotePath = data?.remotePath;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username) ||
          string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(remotePath))
        {
            throw new ArgumentException("request parameters missing...");
        }

        try
        {
            List<DirectoryFiles> remotefiles = new List<DirectoryFiles>();
            _logger.LogInformation("Establishing connection to sftp server..");
            using SftpClient client = new SftpClient(host, port, username, password);
            client.Connect();
            _logger.LogInformation("Connection successful..");
            if (client.Exists(remotePath))
            {
                var directoryfiles = client.ListDirectory(remotePath);
                foreach (var file in directoryfiles)
                {
                    if (!file.IsDirectory)
                    {
                        using var filestream = new MemoryStream();
                        client.DownloadFile(file.FullName, filestream);
                        DirectoryFiles files = new DirectoryFiles
                        {
                            FileName = file.FullName,
                            FileBase64Data = Convert.ToBase64String(filestream.ToArray())
                        };
                        remotefiles.Add(files);
                        client.Delete(file.FullName);
                        filestream.Dispose();
                    }
                }
            }
            client.Disconnect();
            _logger.LogInformation("Connection closed...");
            client.Dispose();
            if (remotefiles.Any())
            {
                _logger.LogInformation("Files downloaded successfully..");
                _logger.LogInformation($"SFTP downloding file(s) function request processing ended..{DateTime.UtcNow.ToString("dd-MM-yyyy")}");
                return new OkObjectResult(remotefiles);
            }
            else
            {
                _logger.LogInformation("No files found in the specified directory");
                _logger.LogInformation($"SFTP downloding file(s) function request processing ended..{DateTime.UtcNow.ToString("dd-MM-yyyy")}");
                return new NotFoundResult();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error occured:{ex.Message}");
            throw new Exception(ex.ToString());
        }
    }
}