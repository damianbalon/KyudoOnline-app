using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KyudoOnLine.Services;

public class RoboflowService
{
    private readonly HttpClient _httpClient;
    private const string API_URL = "https://serverless.roboflow.com";
    private static string API_KEY =>
        SupabaseAuthApp.MauiProgram.Configuration?["Roboflow:ApiKey"]
        ?? throw new InvalidOperationException("Brak Roboflow:ApiKey w appsettings.json");
    private const string WORKSPACE_NAME = "kyudo";
    private const string WORKFLOW_ID = "custom-workflow-2";

    public RoboflowService()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(60); // Wydłuż timeout
    }

    public async Task<RoboflowResponse?> DetectShotsAsync(byte[] imageBytes)
    {
        try
        {
            System.Diagnostics.Debug.WriteLine("=== DetectShotsAsync START ===");
            System.Diagnostics.Debug.WriteLine($"Image size: {imageBytes.Length} bytes");

            string base64Image = Convert.ToBase64String(imageBytes);
            System.Diagnostics.Debug.WriteLine($"Base64 length: {base64Image.Length}");

            var requestBody = new
            {
                api_key = API_KEY,
                inputs = new
                {
                    image = new
                    {
                        type = "base64",
                        value = base64Image
                    }
                }
            };

            string url = $"{API_URL}/{WORKSPACE_NAME}/workflows/{WORKFLOW_ID}";
            System.Diagnostics.Debug.WriteLine($"URL: {url}");

            var jsonContent = JsonSerializer.Serialize(requestBody);
            System.Diagnostics.Debug.WriteLine($"Request JSON length: {jsonContent.Length}");

            var content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

            System.Diagnostics.Debug.WriteLine("Sending request to Roboflow...");
            var response = await _httpClient.PostAsync(url, content);

            System.Diagnostics.Debug.WriteLine($"Response status: {response.StatusCode}");

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                System.Diagnostics.Debug.WriteLine($"ERROR Response: {errorContent}");
                return null;
            }

            var responseContent = await response.Content.ReadAsStringAsync();
            System.Diagnostics.Debug.WriteLine($"SUCCESS Response length: {responseContent.Length}");
            System.Diagnostics.Debug.WriteLine($"Response content: {responseContent}");

            // Sprawdź czy response jest tablicą czy obiektem
            if (responseContent.TrimStart().StartsWith("["))
            {
                System.Diagnostics.Debug.WriteLine("Response is ARRAY");
                var results = JsonSerializer.Deserialize<List<RoboflowResponse>>(responseContent,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                var firstResult = results?.FirstOrDefault();
                System.Diagnostics.Debug.WriteLine($"First result is null: {firstResult == null}");

                if (firstResult != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Model1Predictions: {firstResult.Model1Predictions != null}");
                    System.Diagnostics.Debug.WriteLine($"Predictions: {firstResult.Predictions != null}");
                }

                return firstResult;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine("Response is OBJECT");
                var result = JsonSerializer.Deserialize<RoboflowResponse>(responseContent,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    });

                System.Diagnostics.Debug.WriteLine($"Result is null: {result == null}");

                if (result != null)
                {
                    System.Diagnostics.Debug.WriteLine($"Model1Predictions: {result.Model1Predictions != null}");
                    System.Diagnostics.Debug.WriteLine($"Predictions: {result.Predictions != null}");
                }

                return result;
            }
        }
        catch (TaskCanceledException ex)
        {
            System.Diagnostics.Debug.WriteLine($"TIMEOUT: {ex.Message}");
            return null;
        }
        catch (HttpRequestException ex)
        {
            System.Diagnostics.Debug.WriteLine($"HTTP ERROR: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            return null;
        }
        catch (JsonException ex)
        {
            System.Diagnostics.Debug.WriteLine($"JSON PARSE ERROR: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            return null;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"GENERAL ERROR: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"Type: {ex.GetType().Name}");
            System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");
            return null;
        }
        finally
        {
            System.Diagnostics.Debug.WriteLine("=== DetectShotsAsync END ===");
        }
    }
}

public class RoboflowResponse
{
    [JsonPropertyName("outputs")]
    public List<Output>? Outputs { get; set; }

    [JsonPropertyName("profiler_trace")]
    public List<object>? ProfilerTrace { get; set; }

    [JsonIgnore]
    public Model1Predictions? Model1Predictions => Outputs?.FirstOrDefault()?.Model1Predictions;

    [JsonIgnore]
    public MatoPredictions? Predictions => Outputs?.FirstOrDefault()?.Predictions;
}

public class Output
{
    [JsonPropertyName("model_1_predictions")]
    public Model1Predictions? Model1Predictions { get; set; }

    [JsonPropertyName("predictions")]
    public MatoPredictions? Predictions { get; set; }
}

public class Model1Predictions
{
    [JsonPropertyName("image")]
    public ImageInfo? Image { get; set; }

    [JsonPropertyName("predictions")]
    public List<Detection>? Predictions { get; set; }
}

public class MatoPredictions
{
    [JsonPropertyName("image")]
    public ImageInfo? Image { get; set; }

    [JsonPropertyName("predictions")]
    public List<Detection>? Predictions { get; set; }
}

public class ImageInfo
{
    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }
}

public class Detection
{
    [JsonPropertyName("width")]
    public float Width { get; set; }

    [JsonPropertyName("height")]
    public float Height { get; set; }

    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("confidence")]
    public float Confidence { get; set; }

    [JsonPropertyName("class_id")]
    public int ClassId { get; set; }

    [JsonPropertyName("class")]
    public string? Class { get; set; }

    [JsonPropertyName("detection_id")]
    public string? DetectionId { get; set; }

    [JsonPropertyName("parent_id")]
    public string? ParentId { get; set; }
}