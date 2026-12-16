using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using EmlakOtomasyonu.Entities;
using EmlakOtomasyonu.Forms;

namespace EmlakOtomasyonu.Services
{
    public class AiDescriptionResult
    {
        public bool IsSuccess { get; init; }
        public string Description { get; init; } = string.Empty;
        public bool UsedFallback { get; init; }
        public string SourceLabel { get; init; } = string.Empty;
        public string InfoMessage { get; init; } = string.Empty;
    }

    public class RecommendedPropertyItem
    {
        public Property Property { get; init; } = null!;
        public int MatchScore { get; init; }
        public string Reason { get; init; } = string.Empty;
    }

    public class AiRecommendationResult
    {
        public bool IsSuccess { get; init; }
        public string SummaryText { get; init; } = string.Empty;
        public List<RecommendedPropertyItem> Recommendations { get; init; } = new();
        public bool UsedFallback { get; init; }
        public string SourceLabel { get; init; } = string.Empty;
        public string InfoMessage { get; init; } = string.Empty;
    }

    /// <summary>
    /// Google Gemini API entegrasyonu ve çevrimdışı yerel akıllı yedek (fallback) motorunu sağlayan yapay zeka servisi.
    /// </summary>
    public class AiAssistantService
    {
        private const string GeminiApiBaseUrl = "https://generativelanguage.googleapis.com/v1beta/models";
        private const int PerModelTimeoutSeconds = 8;
        private const int TotalRequestTimeoutSeconds = 15;
        private const int MaxCandidateModels = 3;

        private static readonly string[] PreferredFastModels =
        {
            "gemini-3.5-flash-lite",
            "gemini-3.8-flash"
        };

        private static readonly HttpClient SharedHttpClient = new()
        {
            Timeout = Timeout.InfiniteTimeSpan
        };

        // Static model önbelleği: İlk çalışan model en başa sabitlenir; Form1 ve PropertyEditForm aynı listeyi paylaşır.
        private static readonly SemaphoreSlim ModelDiscoveryLock = new(1, 1);
        private static string? _cachedApiKey;
        private static List<string> _cachedCandidateModels = new();
        private static bool _hasDiscoveredFromApi;

        private static readonly CultureInfo TurkishCulture = new("tr-TR");

        /// <summary>
        /// Gayrimenkul bilgilerinden ikna edici ve profesyonel Türkçe ilan açıklaması üretir.
        /// API anahtarı yoksa veya erişim hatası oluşursa yerel kural tabanlı akıllı motor devreye girer.
        /// </summary>
        public async Task<AiDescriptionResult> GeneratePropertyDescriptionAsync(
            Property property,
            CancellationToken cancellationToken = default)
        {
            if (property == null)
            {
                return new AiDescriptionResult
                {
                    IsSuccess = false,
                    InfoMessage = "Açıklama üretilebilmesi için ilan bilgileri eksik."
                };
            }

            string apiKey = AppConfig.GetGeminiApiKey();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return BuildFallbackDescriptionResult(
                    property,
                    "appsettings.json içinde Gemini API anahtarı tanımlı olmadığı için yerel akıllı açıklama motoru kullanıldı.");
            }

            var stopwatch = Stopwatch.StartNew();
            try
            {
                string prompt = BuildDescriptionPrompt(property);
                var (rawJson, modelUsed) = await CallGeminiApiAsync(apiKey, prompt, cancellationToken);
                string cleaned = ParseDescriptionFromJson(rawJson);

                if (string.IsNullOrWhiteSpace(cleaned))
                {
                    return BuildFallbackDescriptionResult(
                        property,
                        $"Gemini API boş yanıt döndürdüğü için ({stopwatch.Elapsed.TotalSeconds:F1} sn) yerel akıllı açıklama motoru kullanıldı.");
                }

                return new AiDescriptionResult
                {
                    IsSuccess = true,
                    Description = cleaned,
                    UsedFallback = false,
                    SourceLabel = $"Google Gemini ({modelUsed})",
                    InfoMessage = "İlan açıklaması Google Gemini yapay zeka modeli ile başarıyla üretildi."
                };
            }
            catch (OperationCanceledException ex)
            {
                stopwatch.Stop();
                string detail = FormatExceptionReason(ex, cancellationToken.IsCancellationRequested);
                Debug.WriteLine($"[AiAssistantService] Açıklama isteği iptal/zaman aşımı ({stopwatch.Elapsed.TotalSeconds:F1} sn): {detail}");
                return BuildFallbackDescriptionResult(
                    property,
                    $"Gemini API yanıt süresi doldu ({stopwatch.Elapsed.TotalSeconds:F1} sn beklendi, model başı limit: {PerModelTimeoutSeconds} sn; neden: {detail}). Yerel akıllı açıklama motoru devreye alındı.");
            }
            catch (TimeoutException ex)
            {
                stopwatch.Stop();
                Debug.WriteLine($"[AiAssistantService] Açıklama isteği tüm modellerde zaman aşımına uğradı ({stopwatch.Elapsed.TotalSeconds:F1} sn): {ex.Message}");
                return BuildFallbackDescriptionResult(
                    property,
                    $"Gemini modelleri yanıt vermedi ({stopwatch.Elapsed.TotalSeconds:F1} sn beklendi, model başı limit: {PerModelTimeoutSeconds} sn; {Truncate(ex.Message, 180)}). Yerel akıllı açıklama motoru devreye alındı.");
            }
            catch (HttpRequestException ex)
            {
                stopwatch.Stop();
                string detail = FormatExceptionReason(ex, false);
                Debug.WriteLine($"[AiAssistantService] Gemini API ağ hatası ({stopwatch.Elapsed.TotalSeconds:F1} sn): {detail}");
                return BuildFallbackDescriptionResult(
                    property,
                    $"İnternet bağlantısı veya Gemini API erişimi sağlanamadı ({stopwatch.Elapsed.TotalSeconds:F1} sn; neden: {detail}). Yerel akıllı açıklama motoru kullanıldı.");
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                string detail = FormatExceptionReason(ex, false);
                Debug.WriteLine($"[AiAssistantService] Gemini API hatası ({stopwatch.Elapsed.TotalSeconds:F1} sn): {detail}");
                return BuildFallbackDescriptionResult(
                    property,
                    $"Gemini API hatası nedeniyle yerel akıllı açıklama motoru kullanıldı ({stopwatch.Elapsed.TotalSeconds:F1} sn; neden: {detail}).");
            }
        }

        /// <summary>
        /// Müşterinin serbest Türkçe metinle yazdığı kriterlere göre aktif ilanlar arasından en uygunlarını önerir.
        /// API anahtarı yoksa veya erişim hatası oluşursa yerel puanlama algoritması devreye girer.
        /// </summary>
        public async Task<AiRecommendationResult> RecommendPropertiesAsync(
            string customerQuery,
            List<Property> activeProperties,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(customerQuery))
            {
                return new AiRecommendationResult
                {
                    IsSuccess = false,
                    InfoMessage = "Lütfen müşteri kriterini (ör. şehir, bütçe, oda sayısı) yazınız."
                };
            }

            if (activeProperties == null || activeProperties.Count == 0)
            {
                return new AiRecommendationResult
                {
                    IsSuccess = false,
                    InfoMessage = "Öneri yapılabilmesi için sistemde en az bir aktif ilan bulunmalıdır."
                };
            }

            string apiKey = AppConfig.GetGeminiApiKey();
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return BuildFallbackRecommendationResult(
                    customerQuery,
                    activeProperties,
                    "appsettings.json içinde Gemini API anahtarı tanımlı olmadığı için yerel akıllı eşleştirme motoru kullanıldı.");
            }

            var stopwatch = Stopwatch.StartNew();
            try
            {
                string prompt = BuildRecommendationPrompt(customerQuery, activeProperties);
                var (rawJson, modelUsed) = await CallGeminiApiAsync(apiKey, prompt, cancellationToken);

                var parsed = ParseGeminiRecommendations(rawJson, activeProperties);
                if (parsed != null && parsed.Recommendations.Count > 0)
                {
                    return new AiRecommendationResult
                    {
                        IsSuccess = true,
                        SummaryText = parsed.SummaryText,
                        Recommendations = parsed.Recommendations,
                        UsedFallback = false,
                        SourceLabel = $"Google Gemini ({modelUsed})",
                        InfoMessage = "Öneriler Google Gemini yapay zeka modeli ile oluşturuldu."
                    };
                }

                return BuildFallbackRecommendationResult(
                    customerQuery,
                    activeProperties,
                    $"Gemini API yanıtı ayrıştırılamadığı için ({stopwatch.Elapsed.TotalSeconds:F1} sn) yerel akıllı eşleştirme motoru kullanıldı.");
            }
            catch (OperationCanceledException ex)
            {
                stopwatch.Stop();
                string detail = FormatExceptionReason(ex, cancellationToken.IsCancellationRequested);
                Debug.WriteLine($"[AiAssistantService] Öneri isteği iptal/zaman aşımı ({stopwatch.Elapsed.TotalSeconds:F1} sn): {detail}");
                return BuildFallbackRecommendationResult(
                    customerQuery,
                    activeProperties,
                    $"Gemini API yanıt süresi doldu ({stopwatch.Elapsed.TotalSeconds:F1} sn beklendi, model başı limit: {PerModelTimeoutSeconds} sn; neden: {detail}). Yerel akıllı eşleştirme motoru kullanıldı.");
            }
            catch (TimeoutException ex)
            {
                stopwatch.Stop();
                Debug.WriteLine($"[AiAssistantService] Öneri isteği tüm modellerde zaman aşımına uğradı ({stopwatch.Elapsed.TotalSeconds:F1} sn): {ex.Message}");
                return BuildFallbackRecommendationResult(
                    customerQuery,
                    activeProperties,
                    $"Gemini modelleri yanıt vermedi ({stopwatch.Elapsed.TotalSeconds:F1} sn beklendi, model başı limit: {PerModelTimeoutSeconds} sn; {Truncate(ex.Message, 180)}). Yerel akıllı eşleştirme motoru kullanıldı.");
            }
            catch (HttpRequestException ex)
            {
                stopwatch.Stop();
                string detail = FormatExceptionReason(ex, false);
                Debug.WriteLine($"[AiAssistantService] Gemini API öneri ağ hatası ({stopwatch.Elapsed.TotalSeconds:F1} sn): {detail}");
                return BuildFallbackRecommendationResult(
                    customerQuery,
                    activeProperties,
                    $"İnternet bağlantısı veya Gemini API erişimi sağlanamadı ({stopwatch.Elapsed.TotalSeconds:F1} sn; neden: {detail}). Yerel akıllı eşleştirme motoru kullanıldı.");
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                string detail = FormatExceptionReason(ex, false);
                Debug.WriteLine($"[AiAssistantService] Gemini API öneri hatası ({stopwatch.Elapsed.TotalSeconds:F1} sn): {detail}");
                return BuildFallbackRecommendationResult(
                    customerQuery,
                    activeProperties,
                    $"Gemini API hatası nedeniyle yerel akıllı eşleştirme motoru kullanıldı ({stopwatch.Elapsed.TotalSeconds:F1} sn; neden: {detail}).");
            }
        }

        #region Google Gemini API İstemcisi

        /// <summary>
        /// Hem ilan açıklaması hem de emlak önerisi için ortak kullanılan Gemini API çağrı metodu.
        /// Öncelikli hızlı modelleri (gemini-3.5-flash-lite, gemini-3.8-flash) dener, toplamda en fazla 3 aday ve 15 sn sınırı uygular.
        /// </summary>
        private static async Task<(string Text, string ModelUsed)> CallGeminiApiAsync(
            string apiKey,
            string prompt,
            CancellationToken cancellationToken)
        {
            using var totalCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            totalCts.CancelAfter(TimeSpan.FromSeconds(TotalRequestTimeoutSeconds));

            string jsonBody = BuildGeminiRequestJson(prompt);
            List<string> candidateModels = await GetInitialCandidateModelsAsync(apiKey, totalCts.Token).ConfigureAwait(false);

            bool allTimedOut = true;
            string? lastError = null;
            var triedModels = new List<string>();
            bool triedApiDiscovery = false;

            while (triedModels.Count < MaxCandidateModels && !totalCts.IsCancellationRequested)
            {
                bool encounteredNotFound = false;

                foreach (string model in candidateModels)
                {
                    if (triedModels.Count >= MaxCandidateModels || totalCts.IsCancellationRequested)
                    {
                        break;
                    }

                    if (triedModels.Contains(model, StringComparer.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    triedModels.Add(model);
                    using var perModelCts = CancellationTokenSource.CreateLinkedTokenSource(totalCts.Token);
                    perModelCts.CancelAfter(TimeSpan.FromSeconds(PerModelTimeoutSeconds));

                    try
                    {
                        var (isSuccess, statusCode, responseText) =
                            await SendGenerateContentAsync(apiKey, model, jsonBody, perModelCts.Token).ConfigureAwait(false);

                        if (isSuccess)
                        {
                            await PinWorkingModelAsync(apiKey, model, CancellationToken.None).ConfigureAwait(false);
                            string text = ExtractGeneratedText(responseText);
                            return (text, model);
                        }

                        allTimedOut = false;
                        lastError = BuildGeminiErrorMessage(statusCode, responseText, model);
                        Debug.WriteLine($"[AiAssistantService] {lastError}");

                        if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
                        {
                            throw new InvalidOperationException(lastError);
                        }

                        if (statusCode == HttpStatusCode.NotFound)
                        {
                            encounteredNotFound = true;
                            continue;
                        }

                        // 429 (kota/hız limiti) veya 5xx sunucu yoğunluğunda sıradaki hızlı modele geç.
                        if (statusCode == HttpStatusCode.TooManyRequests || (int)statusCode >= 500)
                        {
                            continue;
                        }

                        throw new InvalidOperationException(lastError);
                    }
                    catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                    {
                        lastError = $"'{model}' {PerModelTimeoutSeconds} sn içinde yanıt vermedi";
                        Debug.WriteLine($"[AiAssistantService] {lastError}, sıradaki modele geçiliyor...");
                        continue;
                    }
                }

                // Öncelikli modeller 404 döndüyse ve hâlâ aday hakkı/süre varsa API'den güncel 3.x modellerini bir kez keşfet.
                if (encounteredNotFound && !triedApiDiscovery && triedModels.Count < MaxCandidateModels && !totalCts.IsCancellationRequested)
                {
                    triedApiDiscovery = true;
                    candidateModels = await DiscoverAndCacheModelsAsync(apiKey, totalCts.Token).ConfigureAwait(false);
                    continue;
                }

                break;
            }

            string triedSummary = triedModels.Count > 0
                ? $"Denenen modeller: {string.Join(", ", triedModels)}"
                : "Uygun model bulunamadı";

            if ((allTimedOut || totalCts.IsCancellationRequested) && triedModels.Count > 0)
            {
                throw new TimeoutException($"{triedSummary} ({lastError ?? $"Toplam {TotalRequestTimeoutSeconds} sn sınırı aşıldı"})");
            }

            throw new InvalidOperationException(lastError != null ? $"{lastError} | {triedSummary}" : triedSummary);
        }

        private static string BuildGeminiRequestJson(string prompt)
        {
            var payload = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[] { new { text = prompt } }
                    }
                },
                generationConfig = new
                {
                    temperature = 0.4,
                    maxOutputTokens = 1024,
                    responseMimeType = "application/json"
                }
            };

            return JsonSerializer.Serialize(payload);
        }

        private static async Task<(bool IsSuccess, HttpStatusCode StatusCode, string ResponseText)> SendGenerateContentAsync(
            string apiKey,
            string model,
            string jsonBody,
            CancellationToken cancellationToken)
        {
            string endpoint = $"{GeminiApiBaseUrl}/{Uri.EscapeDataString(model)}:generateContent";
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("x-goog-api-key", apiKey);

            using HttpResponseMessage response = await SharedHttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            string responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            return (response.IsSuccessStatusCode, response.StatusCode, responseText);
        }

        private static async Task<List<string>> GetInitialCandidateModelsAsync(
            string apiKey,
            CancellationToken cancellationToken)
        {
            await ModelDiscoveryLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!string.Equals(_cachedApiKey, apiKey, StringComparison.Ordinal))
                {
                    _cachedApiKey = apiKey;
                    _cachedCandidateModels = new List<string>(PreferredFastModels);
                    _hasDiscoveredFromApi = false;
                }
                else if (_cachedCandidateModels.Count == 0)
                {
                    _cachedCandidateModels = new List<string>(PreferredFastModels);
                }

                return new List<string>(_cachedCandidateModels);
            }
            finally
            {
                ModelDiscoveryLock.Release();
            }
        }

        private static async Task<List<string>> DiscoverAndCacheModelsAsync(
            string apiKey,
            CancellationToken cancellationToken)
        {
            await ModelDiscoveryLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (string.Equals(_cachedApiKey, apiKey, StringComparison.Ordinal) &&
                    _hasDiscoveredFromApi &&
                    _cachedCandidateModels.Count > 0)
                {
                    return new List<string>(_cachedCandidateModels);
                }

                using var discoveryCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                discoveryCts.CancelAfter(TimeSpan.FromSeconds(PerModelTimeoutSeconds));

                List<string> discovered = await DiscoverAvailableModelsAsync(apiKey, discoveryCts.Token).ConfigureAwait(false);
                var merged = new List<string>();
                foreach (string m in PreferredFastModels.Concat(discovered))
                {
                    if (!merged.Contains(m, StringComparer.OrdinalIgnoreCase))
                    {
                        merged.Add(m);
                    }
                }

                _cachedApiKey = apiKey;
                _cachedCandidateModels = merged.Take(MaxCandidateModels).ToList();
                _hasDiscoveredFromApi = true;
                Debug.WriteLine($"[AiAssistantService] Keşfedilen Gemini modelleri (static önbellek): {string.Join(", ", _cachedCandidateModels)}");
                return new List<string>(_cachedCandidateModels);
            }
            finally
            {
                ModelDiscoveryLock.Release();
            }
        }

        private static async Task PinWorkingModelAsync(string apiKey, string workingModel, CancellationToken cancellationToken)
        {
            await ModelDiscoveryLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!string.Equals(_cachedApiKey, apiKey, StringComparison.Ordinal))
                {
                    _cachedApiKey = apiKey;
                    _cachedCandidateModels = new List<string>(PreferredFastModels);
                }

                _cachedCandidateModels.RemoveAll(m => string.Equals(m, workingModel, StringComparison.OrdinalIgnoreCase));
                _cachedCandidateModels.Insert(0, workingModel);

                if (_cachedCandidateModels.Count > MaxCandidateModels)
                {
                    _cachedCandidateModels = _cachedCandidateModels.Take(MaxCandidateModels).ToList();
                }

                Debug.WriteLine($"[AiAssistantService] Çalışan model ilk sıraya sabitlendi: {workingModel}");
            }
            finally
            {
                ModelDiscoveryLock.Release();
            }
        }

        private static async Task<List<string>> DiscoverAvailableModelsAsync(
            string apiKey,
            CancellationToken cancellationToken)
        {
            string url = $"{GeminiApiBaseUrl}?pageSize=100";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("x-goog-api-key", apiKey);

            using HttpResponseMessage response = await SharedHttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            string responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                string errorMsg = BuildGeminiErrorMessage(response.StatusCode, responseText, "models");
                Debug.WriteLine($"[AiAssistantService] Model listesi alınamadı: {errorMsg}");
                throw new InvalidOperationException(errorMsg);
            }

            var eligibleModels = new List<string>();

            using JsonDocument doc = JsonDocument.Parse(responseText);
            if (!doc.RootElement.TryGetProperty("models", out JsonElement modelsArray) ||
                modelsArray.ValueKind != JsonValueKind.Array)
            {
                return eligibleModels;
            }

            foreach (JsonElement modelEl in modelsArray.EnumerateArray())
            {
                if (!modelEl.TryGetProperty("name", out JsonElement nameEl))
                {
                    continue;
                }

                string rawName = nameEl.GetString() ?? string.Empty;
                if (string.IsNullOrWhiteSpace(rawName))
                {
                    continue;
                }

                if (!SupportsGenerateContent(modelEl))
                {
                    continue;
                }

                string modelId = rawName.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                    ? rawName.Substring("models/".Length)
                    : rawName;

                if (!IsSuitableTextModel(modelId))
                {
                    continue;
                }

                eligibleModels.Add(modelId);
            }

            return eligibleModels
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(ScoreModelPriority)
                .ThenBy(m => m.Length)
                .Take(MaxCandidateModels)
                .ToList();
        }

        private static bool SupportsGenerateContent(JsonElement modelEl)
        {
            if (!modelEl.TryGetProperty("supportedGenerationMethods", out JsonElement methodsEl) ||
                methodsEl.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            foreach (JsonElement method in methodsEl.EnumerateArray())
            {
                if (string.Equals(method.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSuitableTextModel(string modelId)
        {
            string lower = modelId.ToLowerInvariant();
            if (!lower.Contains("gemini") && !lower.Contains("hydrogen"))
            {
                return false;
            }

            // Kapatılmış / eski 1.x ve 2.x (ör. gemini-2.5-flash, gemini-2.0-flash, gemini-1.5-*) modellerini hariç tut.
            string[] deprecatedTokens =
            {
                "gemini-1.", "gemini-1-", "gemini-2.", "gemini-2-", "2.5-flash", "2.0-flash", "1.5-flash", "1.5-pro", "gemini-pro"
            };
            foreach (string deprecated in deprecatedTokens)
            {
                if (lower.Contains(deprecated))
                {
                    return false;
                }
            }

            Match versionMatch = Regex.Match(lower, @"gemini-(\d+)(?:\.(\d+))?");
            if (versionMatch.Success && int.TryParse(versionMatch.Groups[1].Value, out int major) && major < 3)
            {
                return false;
            }

            string[] excludedTokens =
            {
                "embedding", "aqa", "imagen", "veo", "tts", "audio",
                "image", "robotics", "computer-use", "live", "transcribe", "learnlm"
            };

            foreach (string token in excludedTokens)
            {
                if (lower.Contains(token))
                {
                    return false;
                }
            }

            return true;
        }

        private static int ScoreModelPriority(string modelId)
        {
            string lower = modelId.ToLowerInvariant();

            // Öncelikli hızlı modeller her zaman en üstte.
            if (string.Equals(lower, "gemini-3.5-flash-lite", StringComparison.OrdinalIgnoreCase))
            {
                return 1000;
            }

            if (string.Equals(lower, "gemini-3.8-flash", StringComparison.OrdinalIgnoreCase))
            {
                return 950;
            }

            int score = 0;

            // Aile önceliği: flash-lite / flash > hydrogen > pro
            if (lower.Contains("flash-lite"))
            {
                score += 520;
            }
            else if (lower.Contains("flash"))
            {
                score += 500;
            }
            else if (lower.Contains("hydrogen"))
            {
                score += 420;
            }
            else if (lower.Contains("pro"))
            {
                score += 380;
            }
            else
            {
                score += 200;
            }

            // Sürüm numarasını (ör. 3.0, 2.5, 2.0, 1.5) daha yüksek önceliğe taşı
            Match versionMatch = Regex.Match(lower, @"(\d+)(?:\.(\d+))?");
            if (versionMatch.Success && int.TryParse(versionMatch.Groups[1].Value, out int major))
            {
                int minor = versionMatch.Groups[2].Success && int.TryParse(versionMatch.Groups[2].Value, out int m) ? m : 0;
                score += (major * 40) + (minor * 4);
            }

            // Kararlı / genel alias modelleri deneysel veya eski sürümlere tercih et
            if (lower.EndsWith("-latest", StringComparison.Ordinal))
            {
                score += 25;
            }

            if (lower.Contains("preview"))
            {
                score -= 20;
            }

            if (lower.Contains("exp"))
            {
                score -= 35;
            }

            if (lower.Contains("thinking"))
            {
                score -= 15;
            }

            if (Regex.IsMatch(lower, @"-\d{3}$"))
            {
                score -= 10;
            }

            return score;
        }

        private static string ExtractGeneratedText(string responseText)
        {
            using JsonDocument doc = JsonDocument.Parse(responseText);
            if (doc.RootElement.TryGetProperty("candidates", out JsonElement candidates) &&
                candidates.GetArrayLength() > 0)
            {
                JsonElement firstCandidate = candidates[0];
                if (firstCandidate.TryGetProperty("content", out JsonElement content) &&
                    content.TryGetProperty("parts", out JsonElement parts) &&
                    parts.GetArrayLength() > 0)
                {
                    var sb = new StringBuilder();
                    foreach (JsonElement part in parts.EnumerateArray())
                    {
                        if (part.TryGetProperty("thought", out JsonElement thoughtEl) &&
                            thoughtEl.ValueKind == JsonValueKind.True)
                        {
                            continue;
                        }

                        if (part.TryGetProperty("text", out JsonElement textElement))
                        {
                            string? piece = textElement.GetString();
                            if (!string.IsNullOrWhiteSpace(piece))
                            {
                                sb.Append(piece);
                            }
                        }
                    }

                    return sb.ToString();
                }
            }

            return string.Empty;
        }

        private static string BuildGeminiErrorMessage(HttpStatusCode statusCode, string responseText, string model)
        {
            string? apiMessage = null;
            string? apiStatus = null;

            try
            {
                if (!string.IsNullOrWhiteSpace(responseText))
                {
                    using JsonDocument doc = JsonDocument.Parse(responseText);
                    if (doc.RootElement.TryGetProperty("error", out JsonElement errorEl))
                    {
                        if (errorEl.TryGetProperty("message", out JsonElement msgEl))
                        {
                            apiMessage = msgEl.GetString();
                        }

                        if (errorEl.TryGetProperty("status", out JsonElement statusEl))
                        {
                            apiStatus = statusEl.GetString();
                        }
                    }
                }
            }
            catch
            {
                // JSON ayrıştırılamazsa ham durum kodu ile devam et.
            }

            string prefix = string.IsNullOrWhiteSpace(apiStatus)
                ? $"HTTP {(int)statusCode} ({model})"
                : $"HTTP {(int)statusCode} {apiStatus} ({model})";

            return string.IsNullOrWhiteSpace(apiMessage)
                ? prefix
                : $"{prefix}: {Truncate(apiMessage.Trim(), 140)}";
        }

        private static string FormatExceptionReason(Exception ex, bool callerCancelled)
        {
            if (callerCancelled)
            {
                return "İşlem kullanıcı tarafından iptal edildi";
            }

            string message = ex.InnerException != null && !string.IsNullOrWhiteSpace(ex.InnerException.Message)
                ? $"{ex.Message} ({ex.InnerException.Message})"
                : ex.Message;

            return Truncate(message, 200);
        }

        private static string Truncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            string trimmed = value.Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed.Substring(0, maxLength - 3) + "...";
        }

        private static string BuildDescriptionPrompt(Property property)
        {
            string priceText = property.Price > 0 ? $"{property.Price:N0} TL" : "Belirtilmedi";
            string areaText = property.AreaSqm > 0 ? $"{property.AreaSqm:N0} m²" : "Belirtilmedi";
            string roomText = string.IsNullOrWhiteSpace(property.RoomCount) ? "Belirtilmedi" : property.RoomCount.Trim();
            string addressText = string.IsNullOrWhiteSpace(property.Address) ? "Belirtilmedi" : property.Address.Trim();

            return
                "Sen profesyonel bir Türk emlak danışmanısın. Aşağıdaki gayrimenkul için müşteriyi ikna eden, düz metin (markdown işareti olmadan), akıcı 2 kısa paragraf (en fazla 100 kelime) Türkçe ilan açıklaması yaz. Verilmeyen özellik uydurma.\n" +
                "Yanıtı SADECE aşağıdaki JSON formatında ver:\n" +
                "{ \"description\": \"Türkçe ilan açıklaması\" }\n\n" +
                $"Başlık: {property.Title} | Tür: {property.ListingType.ToTurkish()} {property.PropertyType.ToTurkish()} | " +
                $"Konum: {property.City}/{property.District} | Alan: {areaText} | Oda: {roomText} | Fiyat: {priceText} | Adres: {addressText}";
        }

        private static string ParseDescriptionFromJson(string rawResponse)
        {
            if (string.IsNullOrWhiteSpace(rawResponse))
            {
                return string.Empty;
            }

            string cleaned = StripCodeFences(rawResponse);
            try
            {
                using JsonDocument doc = JsonDocument.Parse(cleaned);
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("description", out JsonElement descEl))
                {
                    return CleanPlainText(descEl.GetString() ?? string.Empty);
                }
            }
            catch
            {
                // JSON yerine düz metin geldiyse doğrudan temizleyip kullan.
            }

            return CleanPlainText(cleaned);
        }

        private static string StripCodeFences(string rawText)
        {
            string cleaned = rawText.Trim();
            if (cleaned.StartsWith("```", StringComparison.Ordinal))
            {
                int firstNewLine = cleaned.IndexOf('\n');
                int lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
                if (firstNewLine >= 0 && lastFence > firstNewLine)
                {
                    cleaned = cleaned.Substring(firstNewLine + 1, lastFence - firstNewLine - 1).Trim();
                }
            }

            return cleaned;
        }

        private static string BuildRecommendationPrompt(string customerQuery, List<Property> activeProperties)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Sen profesyonel bir Türk emlak danışmanısın. Müşterinin kriterine göre aşağıdaki aktif ilanları değerlendir ve en uygun en fazla 5 ilanı puanlayarak öner.");
            sb.AppendLine("Eğer tam eşleşme yoksa en yakın alternatifleri öner ve özet metinde farkları açıkla.");
            sb.AppendLine("Yanıtı SADECE aşağıdaki JSON formatında ver:");
            sb.AppendLine("{");
            sb.AppendLine("  \"summary\": \"Müşteriye yönelik 2-4 cümlelik Türkçe genel değerlendirme\",");
            sb.AppendLine("  \"recommendations\": [");
            sb.AppendLine("    { \"propertyId\": 1, \"matchScore\": 92, \"reason\": \"Bu ilanın neden önerildiğine dair kısa Türkçe gerekçe\" }");
            sb.AppendLine("  ]");
            sb.AppendLine("}");
            sb.AppendLine();
            sb.AppendLine($"Müşteri Talebi: {customerQuery}");
            sb.AppendLine();
            sb.AppendLine("Aktif İlanlar:");

            foreach (var p in activeProperties)
            {
                sb.AppendLine(
                    $"- ID:{p.Id} | {p.Title} | Tür:{p.PropertyType.ToTurkish()} | İlan:{p.ListingType.ToTurkish()} | " +
                    $"Şehir/İlçe:{p.City}/{p.District} | Oda:{p.RoomCount} | Alan:{p.AreaSqm:N0} m² | Fiyat:{p.Price:N0} TL | Not:{p.Description}");
            }

            return sb.ToString();
        }

        private static AiRecommendationResult? ParseGeminiRecommendations(string rawJson, List<Property> activeProperties)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
            {
                return null;
            }

            string cleaned = rawJson.Trim();
            if (cleaned.StartsWith("```", StringComparison.Ordinal))
            {
                int firstNewLine = cleaned.IndexOf('\n');
                int lastFence = cleaned.LastIndexOf("```", StringComparison.Ordinal);
                if (firstNewLine >= 0 && lastFence > firstNewLine)
                {
                    cleaned = cleaned.Substring(firstNewLine + 1, lastFence - firstNewLine - 1).Trim();
                }
            }

            using JsonDocument doc = JsonDocument.Parse(cleaned);
            JsonElement root = doc.RootElement;

            string summary = root.TryGetProperty("summary", out JsonElement summaryEl)
                ? summaryEl.GetString() ?? string.Empty
                : string.Empty;

            var byId = activeProperties.ToDictionary(p => p.Id);
            var recommendations = new List<RecommendedPropertyItem>();

            if (root.TryGetProperty("recommendations", out JsonElement recArray) &&
                recArray.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in recArray.EnumerateArray())
                {
                    if (!item.TryGetProperty("propertyId", out JsonElement idEl) ||
                        !idEl.TryGetInt32(out int propId) ||
                        !byId.TryGetValue(propId, out Property? property))
                    {
                        continue;
                    }

                    int score = item.TryGetProperty("matchScore", out JsonElement scoreEl) && scoreEl.TryGetInt32(out int s)
                        ? Math.Clamp(s, 0, 100)
                        : 75;

                    string reason = item.TryGetProperty("reason", out JsonElement reasonEl)
                        ? reasonEl.GetString() ?? "Müşteri kriterleriyle uyumlu."
                        : "Müşteri kriterleriyle uyumlu.";

                    if (recommendations.All(r => r.Property.Id != property.Id))
                    {
                        recommendations.Add(new RecommendedPropertyItem
                        {
                            Property = property,
                            MatchScore = score,
                            Reason = reason.Trim()
                        });
                    }
                }
            }

            if (recommendations.Count == 0)
            {
                return null;
            }

            return new AiRecommendationResult
            {
                IsSuccess = true,
                SummaryText = string.IsNullOrWhiteSpace(summary)
                    ? "Müşteri kriterlerinize göre en uygun aktif ilanlar aşağıda sıralanmıştır."
                    : summary.Trim(),
                Recommendations = recommendations.OrderByDescending(r => r.MatchScore).ToList()
            };
        }

        private static string CleanPlainText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string result = text.Replace("**", string.Empty).Replace("##", string.Empty).Trim();
            return result;
        }

        #endregion

        #region Yerel Kural Tabanlı Akıllı Yedek (Fallback) Motoru

        private static AiDescriptionResult BuildFallbackDescriptionResult(Property property, string infoMessage)
        {
            string description = GenerateLocalDescription(property);
            return new AiDescriptionResult
            {
                IsSuccess = true,
                Description = description,
                UsedFallback = true,
                SourceLabel = "Yerel Akıllı Asistan (Çevrimdışı Yedek)",
                InfoMessage = infoMessage
            };
        }

        private static string GenerateLocalDescription(Property property)
        {
            string city = string.IsNullOrWhiteSpace(property.City) ? "Merkezi konumda" : property.City.Trim();
            string district = string.IsNullOrWhiteSpace(property.District) ? string.Empty : property.District.Trim();
            string locationPhrase = string.IsNullOrEmpty(district) ? city : $"{city} / {district}";
            string listingText = property.ListingType.ToTurkish().ToLower(TurkishCulture);
            string typeText = property.PropertyType.ToTurkish().ToLower(TurkishCulture);
            string roomPhrase = !string.IsNullOrWhiteSpace(property.RoomCount)
                ? $"{property.RoomCount.Trim()} planına sahip "
                : string.Empty;
            string areaPhrase = property.AreaSqm > 0
                ? $"{property.AreaSqm:N0} m² kullanım alanlı "
                : string.Empty;
            string pricePhrase = property.Price > 0
                ? $"{property.Price:N0} TL"
                : "rekabetçi fiyat avantajıyla";

            string typeHighlight = property.PropertyType switch
            {
                PropertyType.Daire => "Gün ışığından maksimum fayda sağlayan ferah iç mekanı, kullanışlı yerleşimi ve ulaşım olanaklarına yakınlığı ile hem oturum hem yatırım için öne çıkmaktadır.",
                PropertyType.Villa => "Müstakil yaşam konforunu modern mimariyle birleştiren bu özel mülk, sakin çevresi ve geniş yaşam alanlarıyla aileler için ayrıcalıklı bir seçenek sunmaktadır.",
                PropertyType.Arsa => "Bölgenin gelişim aksında yer alan bu arsa, yüksek prim potansiyeli ve yatırım değeriyle geleceğe yönelik güvenilir bir fırsat oluşturmaktadır.",
                PropertyType.Isyeri => "Yüksek görünürlük ve prestijli lokasyon avantajı sunan bu ticari gayrimenkul, kurumsal faaliyetler ve düzenli kira getirisi için idealdir.",
                _ => "Konumu ve sunduğu özelliklerle bölgede öne çıkan nitelikli bir gayrimenkuldür."
            };

            string listingCallToAction = property.ListingType == ListingType.Satilik
                ? $"Satış fiyatı {pricePhrase} olarak belirlenen bu {typeText}, değerini koruyan lokasyonuyla uzun vadeli kazanç vadetmektedir."
                : $"Aylık {pricePhrase} kira bedeliyle sunulan bu {typeText}, taşınmaya uygun yapısıyla konforlu bir kullanım imkanı sağlamaktadır.";

            string unitPriceSentence = property.Price > 0 && property.AreaSqm > 0
                ? $" Yaklaşık {property.Price / (decimal)property.AreaSqm:N0} TL/m² birim değerine sahiptir."
                : string.Empty;

            string addressNote = !string.IsNullOrWhiteSpace(property.Address)
                ? $" ({property.Address.Trim()})"
                : string.Empty;

            var sb = new StringBuilder();
            sb.Append($"{locationPhrase} bölgesinde yer alan {areaPhrase}{roomPhrase}{listingText} {typeText}, ");
            sb.Append(!string.IsNullOrWhiteSpace(property.Title)
                ? $"\"{property.Title.Trim()}\" portföyü kapsamında sizlerle buluşuyor{addressNote}. "
                : $"yeni sahibini bekliyor{addressNote}. ");
            sb.AppendLine(typeHighlight);
            sb.AppendLine();
            sb.Append(listingCallToAction);
            sb.Append(unitPriceSentence);
            sb.Append(" Detaylı bilgi almak ve yerinde sunum için randevu oluşturabilirsiniz.");

            return sb.ToString().Trim();
        }

        private static AiRecommendationResult BuildFallbackRecommendationResult(
            string customerQuery,
            List<Property> activeProperties,
            string infoMessage)
        {
            var criteria = ParseCriteria(customerQuery);
            var scored = new List<RecommendedPropertyItem>();

            foreach (var property in activeProperties)
            {
                var (score, reasons) = ScoreProperty(property, criteria);
                scored.Add(new RecommendedPropertyItem
                {
                    Property = property,
                    MatchScore = score,
                    Reason = reasons.Count > 0
                        ? string.Join(" • ", reasons)
                        : "Portföydeki mevcut aktif alternatif ilan."
                });
            }

            var topRecommendations = scored
                .OrderByDescending(x => x.MatchScore)
                .ThenBy(x => x.Property.Price)
                .Take(5)
                .ToList();

            string summary = BuildLocalSummary(criteria, topRecommendations, activeProperties.Count);

            return new AiRecommendationResult
            {
                IsSuccess = true,
                SummaryText = summary,
                Recommendations = topRecommendations,
                UsedFallback = true,
                SourceLabel = "Yerel Akıllı Asistan (Çevrimdışı Yedek)",
                InfoMessage = infoMessage
            };
        }

        private sealed class ParsedQueryCriteria
        {
            public string RawQuery { get; init; } = string.Empty;
            public string NormalizedQuery { get; init; } = string.Empty;
            public ListingType? ListingType { get; set; }
            public PropertyType? PropertyType { get; set; }
            public decimal? MaxBudget { get; set; }
            public decimal? MinBudget { get; set; }
            public string? RoomCount { get; set; }
            public double? MinAreaSqm { get; set; }
            public List<string> Keywords { get; init; } = new();
        }

        private static ParsedQueryCriteria ParseCriteria(string query)
        {
            string normalized = NormalizeForSearch(query);
            var criteria = new ParsedQueryCriteria
            {
                RawQuery = query.Trim(),
                NormalizedQuery = normalized
            };

            // İlan türü tespiti
            if (normalized.Contains("kiralik") || normalized.Contains("kira"))
            {
                criteria.ListingType = ListingType.Kiralik;
            }
            else if (normalized.Contains("satilik") || normalized.Contains("satin"))
            {
                criteria.ListingType = ListingType.Satilik;
            }

            // Emlak türü tespiti
            if (normalized.Contains("villa") || normalized.Contains("mustakil"))
            {
                criteria.PropertyType = PropertyType.Villa;
            }
            else if (normalized.Contains("arsa") || normalized.Contains("parsel") || normalized.Contains("tarla"))
            {
                criteria.PropertyType = PropertyType.Arsa;
            }
            else if (normalized.Contains("isyeri") || normalized.Contains("is yeri") || normalized.Contains("ofis") ||
                     normalized.Contains("dukkan") || normalized.Contains("plaza"))
            {
                criteria.PropertyType = PropertyType.Isyeri;
            }
            else if (normalized.Contains("daire") || normalized.Contains("rezidans") || normalized.Contains("ev") ||
                     normalized.Contains("konut"))
            {
                criteria.PropertyType = PropertyType.Daire;
            }

            // Oda sayısı tespiti (ör. 3+1, 2+1)
            Match roomMatch = Regex.Match(normalized, @"\b(\d+)\s*\+\s*(\d+)\b");
            if (roomMatch.Success)
            {
                criteria.RoomCount = $"{roomMatch.Groups[1].Value}+{roomMatch.Groups[2].Value}";
            }

            // Metrekare tespiti (ör. 120 m2, 150 metrekare)
            Match areaMatch = Regex.Match(normalized, @"\b(\d{2,4})\s*(m2|metrekare)\b");
            if (areaMatch.Success && double.TryParse(areaMatch.Groups[1].Value, out double sqm))
            {
                criteria.MinAreaSqm = sqm;
            }

            // Bütçe tespiti (ör. "6 milyon", "7.5m", "45 bin", "6.500.000 tl")
            decimal? detectedBudget = ExtractBudget(normalized);
            if (detectedBudget.HasValue)
            {
                bool isMin = normalized.Contains("ustu") || normalized.Contains("uzeri") || normalized.Contains("en az");
                if (isMin)
                {
                    criteria.MinBudget = detectedBudget.Value;
                }
                else
                {
                    criteria.MaxBudget = detectedBudget.Value;
                }
            }

            // Ek anahtar kelimeler
            string[] notableKeywords =
            {
                "deniz", "havuz", "metro", "otopark", "balkon", "bahce", "imar", "plaza", "sahil", "site", "esyali", "merkezi"
            };
            foreach (string kw in notableKeywords)
            {
                if (normalized.Contains(kw))
                {
                    criteria.Keywords.Add(kw);
                }
            }

            return criteria;
        }

        private static decimal? ExtractBudget(string normalized)
        {
            // "6 milyon", "7,5 milyon", "8.5m"
            Match millionMatch = Regex.Match(normalized, @"\b(\d+(?:[.,]\d+)?)\s*(milyon|mn|m)\b");
            if (millionMatch.Success &&
                decimal.TryParse(millionMatch.Groups[1].Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal millionVal))
            {
                return millionVal * 1_000_000m;
            }

            // "45 bin", "50k"
            Match thousandMatch = Regex.Match(normalized, @"\b(\d+(?:[.,]\d+)?)\s*(bin|k)\b");
            if (thousandMatch.Success &&
                decimal.TryParse(thousandMatch.Groups[1].Value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal thousandVal))
            {
                return thousandVal * 1_000m;
            }

            // "6.000.000" veya "45000 tl"
            Match rawPriceMatch = Regex.Match(normalized, @"\b(\d{1,3}(?:\.\d{3})+|\d{5,9})\s*(tl|lira)?\b");
            if (rawPriceMatch.Success)
            {
                string digits = rawPriceMatch.Groups[1].Value.Replace(".", string.Empty);
                if (decimal.TryParse(digits, out decimal rawVal) && rawVal >= 5_000m)
                {
                    return rawVal;
                }
            }

            return null;
        }

        private static (int Score, List<string> Reasons) ScoreProperty(Property property, ParsedQueryCriteria criteria)
        {
            int score = 35; // Aktif portföy taban puanı
            var reasons = new List<string>();

            string normCity = NormalizeForSearch(property.City);
            string normDistrict = NormalizeForSearch(property.District);
            string normText = NormalizeForSearch($"{property.Title} {property.Address} {property.Description}");

            // Şehir / İlçe kontrolü
            if (!string.IsNullOrEmpty(normCity) && criteria.NormalizedQuery.Contains(normCity))
            {
                score += 25;
                reasons.Add($"Şehir eşleşmesi ({property.City})");
            }
            else if (!string.IsNullOrEmpty(normDistrict) && criteria.NormalizedQuery.Contains(normDistrict))
            {
                score += 25;
                reasons.Add($"İlçe eşleşmesi ({property.District})");
            }

            // İlan türü kontrolü
            if (criteria.ListingType.HasValue)
            {
                if (property.ListingType == criteria.ListingType.Value)
                {
                    score += 15;
                    reasons.Add($"İlan türü uygun ({property.ListingType.ToTurkish()})");
                }
                else
                {
                    score -= 15;
                }
            }

            // Emlak türü kontrolü
            if (criteria.PropertyType.HasValue)
            {
                if (property.PropertyType == criteria.PropertyType.Value)
                {
                    score += 15;
                    reasons.Add($"Emlak türü uygun ({property.PropertyType.ToTurkish()})");
                }
                else
                {
                    score -= 12;
                }
            }

            // Bütçe kontrolü
            if (criteria.MaxBudget.HasValue)
            {
                if (property.Price <= criteria.MaxBudget.Value)
                {
                    score += 20;
                    reasons.Add($"Bütçeye uygun ({property.Price:N0} TL)");
                }
                else if (property.Price <= criteria.MaxBudget.Value * 1.15m)
                {
                    score += 5;
                    reasons.Add($"Bütçeye yakın ({property.Price:N0} TL)");
                }
                else
                {
                    score -= 18;
                }
            }

            if (criteria.MinBudget.HasValue && property.Price >= criteria.MinBudget.Value)
            {
                score += 10;
                reasons.Add($"Hedef fiyat aralığında ({property.Price:N0} TL)");
            }

            // Oda sayısı kontrolü
            if (!string.IsNullOrEmpty(criteria.RoomCount))
            {
                string propRooms = NormalizeForSearch(property.RoomCount).Replace(" ", string.Empty);
                if (propRooms == criteria.RoomCount)
                {
                    score += 15;
                    reasons.Add($"Oda sayısı tam eşleşiyor ({property.RoomCount})");
                }
            }

            // Alan kontrolü
            if (criteria.MinAreaSqm.HasValue)
            {
                if (property.AreaSqm >= criteria.MinAreaSqm.Value)
                {
                    score += 8;
                    reasons.Add($"Geniş alan ({property.AreaSqm:N0} m²)");
                }
            }

            // Ek özellik eşleşmesi
            foreach (string kw in criteria.Keywords)
            {
                if (normText.Contains(kw))
                {
                    score += 6;
                    reasons.Add($"Özellik eşleşmesi ({kw})");
                }
            }

            return (Math.Clamp(score, 10, 99), reasons);
        }

        private static string BuildLocalSummary(
            ParsedQueryCriteria criteria,
            List<RecommendedPropertyItem> topRecommendations,
            int totalActiveCount)
        {
            var detectedParts = new List<string>();
            if (criteria.ListingType.HasValue) detectedParts.Add(criteria.ListingType.Value.ToTurkish());
            if (criteria.PropertyType.HasValue) detectedParts.Add(criteria.PropertyType.Value.ToTurkish());
            if (!string.IsNullOrEmpty(criteria.RoomCount)) detectedParts.Add(criteria.RoomCount);
            if (criteria.MaxBudget.HasValue) detectedParts.Add($"maks. {criteria.MaxBudget.Value:N0} TL");
            if (criteria.MinBudget.HasValue) detectedParts.Add($"min. {criteria.MinBudget.Value:N0} TL");
            if (criteria.MinAreaSqm.HasValue) detectedParts.Add($"min. {criteria.MinAreaSqm.Value:N0} m²");

            string criteriaSummary = detectedParts.Count > 0
                ? $"Algılanan kriterler: {string.Join(", ", detectedParts)}."
                : "Serbest metin kriteriniz portföydeki tüm aktif ilanlarla karşılaştırıldı.";

            int bestScore = topRecommendations.FirstOrDefault()?.MatchScore ?? 0;
            string matchComment = bestScore >= 75
                ? $"Toplam {totalActiveCount} aktif ilan incelendi ve talebinizle yüksek uyum gösteren en uygun {topRecommendations.Count} ilan sıralandı."
                : $"Toplam {totalActiveCount} aktif ilan incelendi. Talebinizle birebir eşleşen tüm kriterler bulunamadığı için portföydeki en yakın {topRecommendations.Count} alternatif önerildi.";

            return $"{criteriaSummary} {matchComment}";
        }

        private static string NormalizeForSearch(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            string lower = input.Trim().ToLower(TurkishCulture);
            return lower
                .Replace('ı', 'i')
                .Replace('ğ', 'g')
                .Replace('ü', 'u')
                .Replace('ş', 's')
                .Replace('ö', 'o')
                .Replace('ç', 'c')
                .Replace('²', '2');
        }

        #endregion
    }
}
