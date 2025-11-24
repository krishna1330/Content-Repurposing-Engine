using Docnet.Core;
using Docnet.Core.Models;
using DocumentFormat.OpenXml.Packaging;
using HtmlAgilityPack;
using ReadSharp;
using System.Net.Http;
using System.Text;

namespace Content_Repurposing_Engine.Utils
{
    public class ExtractText
    {
        public string ExtractTextFromPdf(string filePath)
        {
            using var docReader = DocLib.Instance.GetDocReader(filePath, new PageDimensions(1080, 1920));
            StringBuilder sb = new StringBuilder();

            for (int i = 0; i < docReader.GetPageCount(); i++)
            {
                using var pageReader = docReader.GetPageReader(i);
                sb.Append(pageReader.GetText());
            }

            return sb.ToString();
        }

        public string ExtractTextFromDocx(string filePath)
        {
            using WordprocessingDocument doc = WordprocessingDocument.Open(filePath, false);
            var body = doc.MainDocumentPart.Document.Body;
            return body.InnerText;
        }

        public async Task<string> ExtractTextFromUrl(string url)
        {
            var reader = new Reader();
            var article = await reader.Read(new Uri(url));

            if (article == null || string.IsNullOrWhiteSpace(article.Content))
                return "Unable to extract meaningful content from this URL.";

            // article.Content = HTML → convert to plain text
            var htmlDoc = new HtmlDocument();
            htmlDoc.LoadHtml(article.Content);

            string plainText = htmlDoc.DocumentNode.InnerText;

            // Clean text: remove multiple spaces and newlines
            plainText = System.Text.RegularExpressions.Regex.Replace(plainText, @"\s+", " ").Trim();

            return plainText;
        }
    }
}
