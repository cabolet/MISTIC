using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MCA_Shared.Services
{
    public sealed class OllamaChatResult
    {
        public bool Success { get; init; }
        public string Content { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public long DurationMs { get; init; }
        public string? ErrorMessage { get; init; }
    }

    /// <summary>
    /// Shared HTTP client service for communicating with the local Ollama LLM server.
    /// Configured via appsettings.json section "Ollama".
    /// </summary>
    public class OllamaService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<OllamaService> _logger;

        public OllamaService(
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration,
            ILogger<OllamaService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
        }

        public string BaseUrl => (_configuration["Ollama:BaseUrl"] ?? "http://192.168.4.40:11434").TrimEnd('/');
        public string DefaultModel => _configuration["Ollama:Model"] ?? "mca-astro";
        public int TimeoutSeconds => int.TryParse(_configuration["Ollama:TimeoutSeconds"], out var sec) && sec > 0 ? sec : 180;

        /// <summary>
        /// Checks whether the configured Ollama server is reachable and lists available models.
        /// </summary>
        public async Task<(bool Reachable, string? ErrorMessage)> CheckHealthAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                using var response = await client.GetAsync($"{BaseUrl}/api/tags", cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    return (false, $"HTTP {(int)response.StatusCode} ({response.ReasonPhrase})");
                }
                return (true, null);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Ollama health check failed for {BaseUrl}", BaseUrl);
                return (false, ex.Message);
            }
        }

        /// <summary>
        /// Sends a chat request to Ollama (/api/chat) and returns the assistant response.
        /// </summary>
        public async Task<OllamaChatResult> ChatAsync(
            string userPrompt,
            string? systemPromptOverride = null,
            string? modelOverride = null,
            CancellationToken cancellationToken = default)
        {
            var model = string.IsNullOrWhiteSpace(modelOverride) ? DefaultModel : modelOverride.Trim();
            var sw = Stopwatch.StartNew();

            try
            {
                var messages = new List<object>();
                if (!string.IsNullOrWhiteSpace(systemPromptOverride))
                {
                    messages.Add(new { role = "system", content = systemPromptOverride });
                }
                messages.Add(new { role = "user", content = userPrompt });

                var payload = new
                {
                    model,
                    messages,
                    stream = false
                };

                var json = JsonSerializer.Serialize(payload);
                using var content = new StringContent(json, Encoding.UTF8, "application/json");

                var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);

                using var response = await client.PostAsync($"{BaseUrl}/api/chat", content, cancellationToken);
                var rawBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Ollama returned HTTP {Status}: {Body}", (int)response.StatusCode, rawBody);
                    return new OllamaChatResult
                    {
                        Success = false,
                        Model = model,
                        DurationMs = sw.ElapsedMilliseconds,
                        ErrorMessage = $"Ollama HTTP {(int)response.StatusCode}: {rawBody}"
                    };
                }

                using var doc = JsonDocument.Parse(rawBody);
                var replyText = doc.RootElement.TryGetProperty("message", out var msgEl)
                    && msgEl.TryGetProperty("content", out var contentEl)
                        ? contentEl.GetString() ?? string.Empty
                        : string.Empty;

                return new OllamaChatResult
                {
                    Success = true,
                    Model = model,
                    DurationMs = sw.ElapsedMilliseconds,
                    Content = replyText.Trim()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Ollama model {Model} at {BaseUrl}", model, BaseUrl);
                return new OllamaChatResult
                {
                    Success = false,
                    Model = model,
                    DurationMs = sw.ElapsedMilliseconds,
                    ErrorMessage = ex.Message
                };
            }
        }
    }
}
