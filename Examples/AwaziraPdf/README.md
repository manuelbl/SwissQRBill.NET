# Sample Code for Awazira.Pdf

[Awazira.Pdf](https://www.nuget.org/packages/Awazira.Pdf) is a PDF library for .NET 10. This sample code demonstrates how to generate PDF documents with QR bills using this library.

The *SwissQRBill.NET* comes with its own light-weight PDF generator. However, if an existing project already uses *Awazira.Pdf*, this code can be helpful. Using *Awazira.Pdf* can also be helpful if the QR bill needs to be added to an existing PDF file.

Awazira.Pdf is not open source. The features used in this sample (creating and opening documents, drawing text and paths) are part of its free Core licence, which needs no licence file and no account. See the [licence terms](https://awazira.com/products/pdf/docs/licence-terms/LT-2026-12-05.txt) for details.

Two cases are demonstrated:

- Copying an existing PDF file and adding the QR bill to it
- Creating a new PDF file with a QR bill

Awazira.Pdf draws on a page in one step and does not allow colour changes while a path is under construction. `AwaziraPdfCanvas` therefore records the drawing operations and writes them to the page when the canvas is closed.

## Font

The QR bill text is drawn with the *Liberation Sans* font, which is embedded (as a subset) into the generated PDF. Unlike the standard PDF font Helvetica, it covers all characters allowed in QR bills, including the extended Latin characters (e.g. *ř* or *Ł*).

The font files in the [Fonts](AwaziraPdf/Fonts) folder are made available by Google and Red Hat under the SIL Open Font License, Version 1.1 (see [OFL.txt](AwaziraPdf/Fonts/OFL.txt)). If you use them in your product, you will likely need to include their copyright and license information.
