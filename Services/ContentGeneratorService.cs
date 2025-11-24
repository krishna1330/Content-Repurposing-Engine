using Microsoft.Graph;
using OpenAI;
using OpenAI.Chat;
using Org.BouncyCastle.Asn1.Crmf;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Content_Repurposing_Engine.Services
{
    public class ContentGeneratorService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;

        public ContentGeneratorService(IConfiguration config)
        {
            _apiKey = config["OpenAI:ApiKey"];
            _httpClient = new HttpClient();
        }

        public async Task<string> GenerateContentAsync(
            string extractedText,
            List<string> platforms,
            string? customPrompt)
        {
            string prompt = BuildPrompt(extractedText, platforms, customPrompt);

            var requestData = new
            {
                model = "gpt-4o-mini",
                messages = new[]
                {
                    new {
                        role = "user",
                        content = prompt
                    }
                }
            };

            string json = JsonSerializer.Serialize(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _apiKey);

            var response = await _httpClient.PostAsync(
                "https://api.openai.com/v1/chat/completions", content);

            var responseJson = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(responseJson);
            string result =
                doc.RootElement.GetProperty("choices")[0]
                   .GetProperty("message")
                   .GetProperty("content")
                   .GetString();

            return result;
        }

        private string BuildPrompt(string content, List<string> platforms, string? custom)
        {
            string instructions = "";

            foreach (var p in platforms)
            {
                if (p == "LinkedIn")
                    instructions +=
                    """
                    ### LinkedIn Post
                    - Max 1300 characters
                    - Professional, insightful, value-driven tone
                    - Strong hook in the first line
                    - Use short paragraphs and line breaks for readability
                    - End with a clear takeaway or call-to-action
                    - Include 3-5 relevant hashtags
                    """;

                if (p == "Twitter")
                    instructions +=
                    """
                    ### Twitter/X Thread
                    - 3-7 tweets in numbered format
                    - First tweet must have a strong hook
                    - Each tweet should be concise and engaging
                    - Use simple language and occasional emojis
                    - Final tweet must include a clear CTA
                    - Add 2-4 trending/relevant hashtags
                    """;

                if (p == "Blog")
                    instructions +=
                    """
                    ### Short Blog
                    - 500-700 words
                    - Use H2/H3 headings for structure
                    - SEO-friendly with keywords naturally included
                    - Professional yet conversational tone
                    - Include examples, bullet points, and a conclusion
                    """;

                if (p == "Reddit")
                    instructions +=
                    """
                    ### Reddit Post
                    - Conversational, authentic tone
                    - No emojis, keep it text-only
                    - Use storytelling or relatable examples
                    - Encourage discussion by ending with a question
                    """;

                if (p == "YouTube")
                    instructions +=
                    """
                    ### YouTube Description
                    - Strong, attention-grabbing intro in 2-3 sentences
                    - Bullet key points or highlights of the video
                    - Include timestamps if relevant
                    - End with a CTA (subscribe, like, comment)
                    - Add 5-10 relevant tags/keywords at the bottom
                    """;

                if (p == "Newsletter")
                    instructions +=
                    """
                    ### Newsletter
                    - Professional yet approachable tone
                    - Use scannable sections with headings and bullet points
                    - Include a short intro, main content, and closing CTA
                    - Keep sentences concise for readability
                    """;
            }

            return
            $"""
            You are the ultimate content repurposing engine. 
            Your role is to take the provided content and transform it into platform-specific versions 
            that maximize engagement, clarity, and relevance.

            ---CONTENT---
            {content}

            ---GENERATE---
            {instructions}

            ---CUSTOM---
            {custom}

            Return clean, well-formatted output for each selected platform only.
            """;
        }

    }
}
