//
// Swiss QR Bill Generator for .NET
// Copyright (c) 2019 Manuel Bleichenbacher
// Licensed under MIT License
// https://opensource.org/licenses/MIT
//

using System;
using System.IO;
using System.Reflection;
using Codecrete.SwissQRBill.Generator;


namespace Codecrete.SwissQRBill.Examples.AwaziraPdf
{
    /// <summary>
    /// Sample program showing how to use the AwaziraPdfCanvas for adding QR bills
    /// to existing PDF documents and for creating new ones.
    /// <para>
    /// The features used here are part of the free Awazira.Pdf Core licence.</para>
    /// </summary>
    internal class Program
    {
        private static void Main(string[] args)
        {
            var bill = CreateBillData();

            // Add QR bill to a copy of an existing PDF file
            string destPath = "invoice-with-qr-bill.pdf";
            using (var fs = new FileStream(destPath, FileMode.Create))
            using (var canvas = new AwaziraPdfCanvas(OpenPdfInvoice("invoice-without-qr-bill.pdf"), fs, AwaziraPdfCanvas.LastPage))
            {
                QRBill.Draw(bill, canvas);
            }

            Console.WriteLine($"QR bill saved at {Path.GetFullPath(destPath)}");

            // Generate QR bill in new file
            string path = "qrbill.pdf";
            bill.Format.SeparatorType = SeparatorType.DottedLineWithScissors;
            using (var canvas = new AwaziraPdfCanvas(path, 210, 297))
            {
                QRBill.Draw(bill, canvas);
            }

            Console.WriteLine($"QR bill saved at {Path.GetFullPath(path)}");
        }

        private static Bill CreateBillData()
        {
            var bill = new Bill
            {
                Format = new BillFormat
                {
                    Language = Language.DE,
                    OutputSize = OutputSize.A4PortraitSheet
                },
                Account = "CH48 0900 0000 8575 7337 2",
                Creditor = new Address
                {
                    Name = "Omnia Trading AG",
                    Street = "Allmendweg",
                    HouseNo = "30",
                    PostalCode = "4528",
                    Town = "Zuchwil",
                    CountryCode = "CH"
                },
                Amount = 1756.05m,
                Currency = "CHF",
                Debtor = new Address
                {
                    Name = "Machina Futura AG",
                    Street = "Alte Fabrik",
                    HouseNo = "3A",
                    PostalCode = "8400",
                    Town = "Winterthur",
                    CountryCode = "CH"
                },
                UnstructuredMessage = "Auftrag 2830188 / Rechnung 2021007834"
            };

            bill.CreateAndSetCreditorReference("2021007834");
            return bill;
        }

        private static Stream OpenPdfInvoice(string filename)
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceStream = assembly.GetManifestResourceStream(typeof(Program), $"PdfFile.{filename}");
            if (resourceStream == null)
            {
                throw new FileNotFoundException($"Resource not found: PdfFile.{filename}");
            }

            return resourceStream;
        }
    }
}
