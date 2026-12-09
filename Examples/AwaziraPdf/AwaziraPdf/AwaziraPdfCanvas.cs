//
// Swiss QR Bill Generator for .NET
// Copyright (c) 2026 Florian Blischke
// Licensed under MIT License
// https://opensource.org/licenses/MIT
//

using System;
using System.Collections.Generic;
using System.IO;
using Awazira.Pdf.Document;
using Awazira.Pdf.Fonts;
using Awazira.Pdf.Graphics;
using Codecrete.SwissQRBill.Generator.Canvas;
using Color = Awazira.Pdf.Layout.Color;

namespace Codecrete.SwissQRBill.Examples.AwaziraPdf
{
    /// <summary>
    /// Canvas for generating PDF files with Awazira.Pdf.
    /// <para>
    /// PDF generation supports two modes: creating a new PDF file and adding
    /// a QR bill to an existing PDF file (on an existing or a new page).
    /// </para>
    /// <para>
    /// Awazira.Pdf draws on a page in one step. This canvas therefore records
    /// the drawing operations and writes them to the page when the canvas is
    /// closed. As PDF does not allow colour changes while a path is under
    /// construction, the path segments are collected and written after the
    /// colour and line settings.
    /// </para>
    /// <para>
    /// The text is drawn with the <i>Liberation Sans</i> font, which is embedded (as a subset)
    /// into the PDF. Unlike Helvetica, it covers all characters allowed in QR bills.
    /// </para>
    /// </summary>
    public class AwaziraPdfCanvas : AbstractCanvas
    {
        /// <summary>
        /// Adds the QR bill to the last page of the existing document.
        /// </summary>
        public const int LastPage = -1;

        /// <summary>
        /// Adds the QR bill on a new A4 page at the end of the document.
        /// </summary>
        public const int NewPageAtEnd = -2;

        private const string FontFamily = "Liberation Sans";

        // Font files are loaded once; the embedded fonts are created per document
        // as each document embeds its own subset.
        private static readonly Lazy<OpenTypeFont> RegularFontProgram = new Lazy<OpenTypeFont>(() => LoadFontProgram("LiberationSans-Regular.ttf"));
        private static readonly Lazy<OpenTypeFont> BoldFontProgram = new Lazy<OpenTypeFont>(() => LoadFontProgram("LiberationSans-Bold.ttf"));

        private PdfDocument _document;
        private PdfEmbeddedFont _regularFont;
        private PdfEmbeddedFont _boldFont;
        private PdfPage _page;
        private Stream _destination;
        private string _destinationPath;
        private MemoryStream _memoryStream;
        private readonly List<Action<PdfCanvas>> _operations = new List<Action<PdfCanvas>>();
        private List<Action<PdfCanvas>> _path = new List<Action<PdfCanvas>>();

        /// <summary>
        /// Creates a new PDF document with a single page of the specified size.
        /// The result can be retrieved with <see cref="ToByteArray"/>.
        /// </summary>
        /// <param name="width">The page width, in mm.</param>
        /// <param name="height">The page height, in mm.</param>
        public AwaziraPdfCanvas(double width, double height)
        {
            _memoryStream = new MemoryStream();
            _destination = _memoryStream;
            CreateDocument(width, height);
        }

        /// <summary>
        /// Creates a new PDF file with a single page of the specified size.
        /// </summary>
        /// <param name="path">The path of the file to create.</param>
        /// <param name="width">The page width, in mm.</param>
        /// <param name="height">The page height, in mm.</param>
        public AwaziraPdfCanvas(string path, double width, double height)
        {
            _destinationPath = path;
            CreateDocument(width, height);
        }

        /// <summary>
        /// Creates a new PDF document with a single page of the specified size
        /// and writes it to the stream. The stream is not closed.
        /// </summary>
        /// <param name="stream">The stream to write to.</param>
        /// <param name="width">The page width, in mm.</param>
        /// <param name="height">The page height, in mm.</param>
        public AwaziraPdfCanvas(Stream stream, double width, double height)
        {
            _destination = stream;
            CreateDocument(width, height);
        }

        /// <summary>
        /// Opens an existing PDF file for adding a QR bill and saves the result as a new file.
        /// </summary>
        /// <param name="sourcePath">The path of the existing PDF file.</param>
        /// <param name="destPath">The path of the file to create.</param>
        /// <param name="pageNo">The page number (starting at 1), <see cref="LastPage"/> or <see cref="NewPageAtEnd"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">The page number is not valid for the document.</exception>
        public AwaziraPdfCanvas(string sourcePath, string destPath, int pageNo)
        {
            _destinationPath = destPath;
            OpenDocument(PdfDocument.Open(sourcePath), pageNo);
        }

        /// <summary>
        /// Opens an existing PDF document for adding a QR bill and writes the result to a stream.
        /// The streams are not closed.
        /// </summary>
        /// <param name="source">The stream with the existing PDF document.</param>
        /// <param name="destination">The stream to write to.</param>
        /// <param name="pageNo">The page number (starting at 1), <see cref="LastPage"/> or <see cref="NewPageAtEnd"/>.</param>
        /// <exception cref="ArgumentOutOfRangeException">The page number is not valid for the document.</exception>
        public AwaziraPdfCanvas(Stream source, Stream destination, int pageNo)
        {
            _destination = destination;
            OpenDocument(PdfDocument.Open(source), pageNo);
        }

        private void CreateDocument(double width, double height)
        {
            SetupFontMetrics(FontFamily);
            _document = PdfDocument.Create();
            try
            {
                _document.Info.Title = "Swiss QR Bill";
                _page = _document.Pages.Add(new PdfPageSize(width * MmToPt, height * MmToPt));
                CreateFonts();
            }
            catch
            {
                // The constructor fails, so Dispose() will never be called: release the document now.
                DiscardDocument();
                throw;
            }
        }

        private void OpenDocument(PdfDocument document, int pageNo)
        {
            _document = document;
            try
            {
                SetupFontMetrics(FontFamily);
                int numPages = _document.Pages.Count;
                if (pageNo == NewPageAtEnd)
                {
                    _page = _document.Pages.Add(PdfPageSize.A4);
                }
                else if (pageNo == LastPage && numPages > 0)
                {
                    _page = _document.Pages[numPages - 1];
                }
                else if (pageNo >= 1 && pageNo <= numPages)
                {
                    _page = _document.Pages[pageNo - 1];
                }
                else
                {
                    throw new ArgumentOutOfRangeException(nameof(pageNo), pageNo,
                        $"Page number must be between 1 and {numPages}, {nameof(LastPage)} or {nameof(NewPageAtEnd)}.");
                }

                CreateFonts();
            }
            catch
            {
                // The constructor fails, so Dispose() will never be called: release the document now.
                // Nothing is written to the destination.
                DiscardDocument();
                throw;
            }
        }

        private void CreateFonts()
        {
            _regularFont = new PdfEmbeddedFont(RegularFontProgram.Value, PdfEmbeddedFontOptions.Default);
            _boldFont = new PdfEmbeddedFont(BoldFontProgram.Value, PdfEmbeddedFontOptions.Default);
        }

        private static OpenTypeFont LoadFontProgram(string fileName)
        {
            using var stream = typeof(AwaziraPdfCanvas).Assembly.GetManifestResourceStream(typeof(AwaziraPdfCanvas), $"Fonts.{fileName}")
                ?? throw new FileNotFoundException($"Resource not found: Fonts.{fileName}");
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            return OpenTypeFont.Load(buffer.ToArray(), 0);
        }

        private void DiscardDocument()
        {
            var document = _document;
            DiscardDocumentState();
            document?.Dispose();
        }

        /// <inheritdoc />
        public override void SetTransformation(double translateX, double translateY, double rotate, double scaleX, double scaleY)
        {
            translateX *= MmToPt;
            translateY *= MmToPt;
            double cos = Math.Cos(rotate);
            double sin = Math.Sin(rotate);

            // Replace the previous transformation: translate, then rotate, then scale
            _operations.Add(canvas => canvas
                .RestoreState()
                .SaveState()
                .Transform(cos * scaleX, sin * scaleX, -sin * scaleY, cos * scaleY, translateX, translateY));
        }

        /// <inheritdoc />
        public override void PutText(string text, double x, double y, int fontSize, bool isBold)
        {
            x *= MmToPt;
            y *= MmToPt;
            PdfFont font = isBold ? _boldFont : _regularFont;

            _operations.Add(canvas => canvas
                .BeginText()
                .SetFont(font, fontSize)
                .MoveText(x, y)
                .ShowText(text)
                .EndText());
        }

        /// <inheritdoc />
        public override void StartPath()
        {
            _path = new List<Action<PdfCanvas>>();
        }

        /// <inheritdoc />
        public override void MoveTo(double x, double y)
        {
            x *= MmToPt;
            y *= MmToPt;
            _path.Add(canvas => canvas.MoveTo(x, y));
        }

        /// <inheritdoc />
        public override void LineTo(double x, double y)
        {
            x *= MmToPt;
            y *= MmToPt;
            _path.Add(canvas => canvas.LineTo(x, y));
        }

        /// <inheritdoc />
        public override void CubicCurveTo(double x1, double y1, double x2, double y2, double x, double y)
        {
            x1 *= MmToPt;
            y1 *= MmToPt;
            x2 *= MmToPt;
            y2 *= MmToPt;
            x *= MmToPt;
            y *= MmToPt;
            _path.Add(canvas => canvas.CurveTo(x1, y1, x2, y2, x, y));
        }

        /// <inheritdoc />
        public override void AddRectangle(double x, double y, double width, double height)
        {
            x *= MmToPt;
            y *= MmToPt;
            width *= MmToPt;
            height *= MmToPt;
            _path.Add(canvas => canvas.Rectangle(x, y, width, height));
        }

        /// <inheritdoc />
        public override void CloseSubpath()
        {
            _path.Add(canvas => canvas.ClosePath());
        }

        /// <inheritdoc />
        public override void FillPath(int color, bool smoothing = true)
        {
            PdfColor fillColor = ToPdfColor(color);
            var path = TakePath();
            _operations.Add(canvas =>
            {
                canvas.SetFillColor(fillColor);
                path(canvas);
                canvas.Fill();
            });
        }

        /// <inheritdoc />
        public override void StrokePath(double strokeWidth, int color, LineStyle lineStyle = LineStyle.Solid, bool smoothing = true)
        {
            PdfColor strokeColor = ToPdfColor(color);
            double[] pattern;
            switch (lineStyle)
            {
                case LineStyle.Dashed:
                    pattern = new[] { 4 * strokeWidth };
                    break;
                case LineStyle.Dotted:
                    pattern = new[] { 0, 3 * strokeWidth };
                    break;
                default:
                    pattern = Array.Empty<double>();
                    break;
            }
            PdfLineCap lineCap = lineStyle == LineStyle.Dotted ? PdfLineCap.Round : PdfLineCap.Butt;

            var path = TakePath();
            _operations.Add(canvas =>
            {
                canvas
                    .SetStrokeColor(strokeColor)
                    .SetLineWidth(strokeWidth)
                    .SetLineCap(lineCap)
                    .SetDash(pattern, 0);
                path(canvas);
                canvas.Stroke();
            });
        }

        private Action<PdfCanvas> TakePath()
        {
            var segments = _path;
            _path = new List<Action<PdfCanvas>>();
            return canvas =>
            {
                foreach (var segment in segments)
                {
                    segment(canvas);
                }
            };
        }

        private static PdfColor ToPdfColor(int color)
        {
            const double scale = 1.0 / 255;
            return Color.Rgb(scale * ((color >> 16) & 0xff), scale * ((color >> 8) & 0xff), scale * (color & 0xff));
        }

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">The canvas was not created with the
        /// (width, height) constructor, or the method has already been called.</exception>
        public override byte[] ToByteArray()
        {
            if (_memoryStream == null)
            {
                throw new InvalidOperationException(
                    "ToByteArray is only available for canvases created with the (width, height) constructor, and only once.");
            }

            var buffer = _memoryStream;
            _memoryStream = null;
            Close();
            return buffer.ToArray();
        }

        /// <summary>
        /// Draws the recorded operations onto the page and saves the document.
        /// </summary>
        protected void Close()
        {
            if (_document == null)
            {
                return;
            }

            // Clear the state first so a failed save is not retried by Dispose().
            var document = _document;
            var page = _page;
            var operations = _operations.ToArray();
            var destinationPath = _destinationPath;
            var destination = _destination;
            DiscardDocumentState();
            try
            {
                page.Overlay(canvas =>
                {
                    canvas.SaveState();
                    canvas.SaveState();
                    foreach (var operation in operations)
                    {
                        operation(canvas);
                    }
                    canvas.RestoreState();
                    canvas.RestoreState();
                });

                if (destinationPath != null)
                {
                    document.Save(destinationPath);
                }
                else
                {
                    document.Save(destination);
                }
            }
            finally
            {
                document.Dispose();
            }
        }

        private void DiscardDocumentState()
        {
            _document = null;
            _page = null;
            _regularFont = null;
            _boldFont = null;
            _operations.Clear();
        }

        /// <inheritdoc />
        protected override void Dispose(bool disposing)
        {
            Close();
        }
    }
}
