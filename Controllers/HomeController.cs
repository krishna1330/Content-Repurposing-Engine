using Content_Repurposing_Engine.Services;
using Content_Repurposing_Engine.Utils;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Content_Repurposing_Engine.Models;
using iTextSharp.text;
using iTextSharp.text.pdf;
using NPOI.XWPF.UserModel;

namespace Content_Repurposing_Engine.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ExtractText _extract;
        private readonly ContentGeneratorService _generator;
        private readonly SupabaseContentService _contentDb;

        public HomeController(
            ILogger<HomeController> logger,
            ContentGeneratorService generator,
            SupabaseContentService contentDb)
        {
            _logger = logger;
            _extract = new ExtractText();
            _generator = generator;
            _contentDb = contentDb;
        }

        public IActionResult Index()
        {
            return View();
        }

        // ============================================================
        // GENERATE CONTENT
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> UploadFile(
            IFormFile file,
            string urlInput,
            string textInput,
            string inputType,
            List<string> platforms,
            string customPrompt)
        {
            string extracted = "";

            if (inputType == "file")
            {
                var filePath = Path.Combine(Path.GetTempPath(), file.FileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                    await file.CopyToAsync(stream);

                extracted = file.FileName.EndsWith(".pdf")
                    ? _extract.ExtractTextFromPdf(filePath)
                    : _extract.ExtractTextFromDocx(filePath);
            }
            else if (inputType == "url")
            {
                extracted = await _extract.ExtractTextFromUrl(urlInput);
            }
            else
            {
                extracted = textInput;
            }

            string output = await _generator.GenerateContentAsync(
                extracted,
                platforms,
                customPrompt);

            if (User.Identity.IsAuthenticated)
            {
                var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

                await _contentDb.SaveUserContentAsync(
                    userId,
                    inputType,
                    extracted,
                    platforms,
                    customPrompt,
                    output
                );
            }

            return View("GeneratedContent", output);
        }

        // ============================================================
        // HISTORY
        // ============================================================
        public async Task<IActionResult> History()
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("AuthPage", "Auth");

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var history = await _contentDb.GetUserHistoryAsync(userId);

            return View(history);
        }

        // ============================================================
        // DELETE ITEM
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> Delete(Guid id)
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("AuthPage", "Auth");

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

            await _contentDb.DeleteContentAsync(id, userId);

            return RedirectToAction("History");
        }

        // ============================================================
        // UPDATE ITEM
        // ============================================================
        [HttpPost]
        public async Task<IActionResult> Update(Guid id, string updatedText)
        {
            if (!User.Identity.IsAuthenticated)
                return RedirectToAction("AuthPage", "Auth");

            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);

            await _contentDb.UpdateContentAsync(id, userId, updatedText);

            return RedirectToAction("History");
        }

        // ============================================================
        // DOWNLOAD TXT
        // ============================================================
        public async Task<IActionResult> DownloadTxt(Guid id)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var item = await _contentDb.GetSingleContentAsync(id, userId);
            if (item == null) return NotFound();

            var bytes = System.Text.Encoding.UTF8.GetBytes(item.GeneratedOutput);
            return File(bytes, "text/plain", "generated_content.txt");
        }

        // ============================================================
        // DOWNLOAD PDF  (iTextSharp Document FIXED)
        // ============================================================
        public async Task<IActionResult> DownloadPdf(Guid id)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var item = await _contentDb.GetSingleContentAsync(id, userId);
            if (item == null) return NotFound();

            using var ms = new MemoryStream();

            // FIXED ? Fully qualified name
            iTextSharp.text.Document pdfDoc = new iTextSharp.text.Document();
            PdfWriter.GetInstance(pdfDoc, ms);

            pdfDoc.Open();
            pdfDoc.Add(new iTextSharp.text.Paragraph(item.GeneratedOutput));
            pdfDoc.Close();

            return File(ms.ToArray(), "application/pdf", "generated_content.pdf");
        }

        // ============================================================
        // DOWNLOAD DOCX
        // ============================================================
        public async Task<IActionResult> DownloadDocx(Guid id)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
            var item = await _contentDb.GetSingleContentAsync(id, userId);
            if (item == null) return NotFound();

            using var ms = new MemoryStream();
            var doc = new XWPFDocument();
            var para = doc.CreateParagraph();
            var run = para.CreateRun();
            run.SetText(item.GeneratedOutput);

            doc.Write(ms);

            return File(
                ms.ToArray(),
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "generated_content.docx"
            );
        }
    }
}
