using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;

using Telerik.Export.Core;
using Telerik.Documents.Flow.Model;
using Telerik.Documents.Flow.Model.Styles;
using Telerik.Documents.Flow.Model.Collections;
using Telerik.Documents.Flow.FormatProviders.Docx;
using Telerik.Documents.Flow.FormatProviders.Html;

namespace Telerik.Examples.Mvc.Controllers.Editor
{
    public class Editor_Header_And_Footer_SimulationController : Controller
    {
        private readonly IWebHostEnvironment _hostingEnvironment;
        private readonly TimeSpan _defaultTimeout = new TimeSpan(0, 1, 0);

        public Editor_Header_And_Footer_SimulationController(IWebHostEnvironment hostingEnvironment)
        {
            _hostingEnvironment = hostingEnvironment;
        }


        public IActionResult Editor_Header_And_Footer_Simulation()
        {
            string docXFilePath = Path.Combine(_hostingEnvironment.WebRootPath, "files", "sample.docx");

            DocxFormatProvider docxProvider = new();
            HtmlFormatProvider htmlProvider = new();
            RadFlowDocument? document = null;
            Paragraph headers = null;
            InlineCollection headerBlockContent;
            InlineCollection footerBlockContent;
            Paragraph footers = null;

            using (FileStream input = new FileStream(docXFilePath, FileMode.Open))
            {
                document = docxProvider.Import(input, _defaultTimeout);
                headers = (Paragraph) document.Sections.First().Headers.Default.Blocks.First();
                headerBlockContent = headers.Inlines;
                footers = (Paragraph) document.Sections.First().Footers.Default.Blocks.First();
                footerBlockContent = footers.Inlines;
            }
            var htmlString = htmlProvider.Export(document, _defaultTimeout);
            var headerString = headerBlockContent[0].ToString();
            var footerString = footerBlockContent[1].ToString();

            ViewData["htmlString"] = htmlString;
            ViewData["headerString"] = headerString;
            ViewData["footerString"] = footerString;

            return View();
        }
        [HttpPost]
        public ActionResult Export(EditorExportData data)
        {
            string editorHtml = data.Value;
            string encodedHtml = System.Net.WebUtility.HtmlDecode(data.Value);
            string classNameHeader = "header";
            string classNameFooter = "footer";
            string patternHeader = $"<p\\s+class=\"{classNameHeader}\"[^>]*>.*?</p>";
            string patternFooter = $"<p\\s+class=\"{classNameFooter}\"[^>]*>.*?</p>";
            Regex regexHeader = new Regex(patternHeader);
            Regex regexFooter = new Regex(patternFooter);
            string header = regexHeader.Match(encodedHtml).Value;
            string footer = regexFooter.Match(encodedHtml).Value;
            encodedHtml = encodedHtml.Replace(header, "").Replace(footer, "");
            data.Value = System.Net.WebUtility.HtmlEncode(encodedHtml);

            header = header.Replace("<p class=\"header\">", "").Replace("</p>", "");
            footer = footer.Replace("<p class=\"footer\">", "").Replace("</p>", "");

            DocxFormatProvider docxProvider = new();
            var exportFileStreamRaw = EditorExport.Export(data);
            byte[] exportFileStreamProcessed;
            using (Stream output = exportFileStreamRaw.FileStream)
            {
                var document = docxProvider.Import(output, _defaultTimeout);
                Header defaultHeader = document.Sections.First().Headers.Add();
                Paragraph defaultHeaderParagraph = defaultHeader.Blocks.AddParagraph();
                defaultHeaderParagraph.TextAlignment = Alignment.Center;
                defaultHeaderParagraph.Inlines.AddRun(header);

                Footer defaultFooter = document.Sections.First().Footers.Add();
                Paragraph defaultFooterParagraph = defaultFooter.Blocks.AddParagraph();
                defaultFooterParagraph.TextAlignment = Alignment.Center;
                defaultFooterParagraph.Inlines.AddRun(footer);
                exportFileStreamProcessed = docxProvider.Export(document, _defaultTimeout);
            }
            try
            {
                return File(exportFileStreamProcessed, "application/octet-stream", data.FileName + ".docx");
            }
            catch
            {
                return RedirectToAction("Editor_Header_And_Footer_Simulation", "Editor_Header_And_Footer_Simulation");
            }
        }
    }
}