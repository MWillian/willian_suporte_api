using WillianSuporte.Domain.DTOs;
using WillianSuporte.Domain.PdfGenerator;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace WillianSuporte.Infrastructure.PdfGenerator
{
    public class ReceiptReportGenerator : IReceiptReportGenerator
    {
        public byte[] GenerateReceiptPdf(ReceiptReportDto receipt)
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.5f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(10).FontFamily(Fonts.Arial));

                    page.Content().Element(c => ComposeForm(c, receipt));
                    page.Footer().Element(ComposeFooter);
                });
            });
            return document.GeneratePdf();
        }

        private void ComposeForm(IContainer container, ReceiptReportDto receipt)
        {
            container.Column(column =>
            {
                column.Item().Border(1).BorderColor(Colors.Black).Background(Colors.Grey.Lighten3).Padding(8).AlignCenter()
                    .Text("WILLIANSUPORTE - RECIBO DE PAGAMENTO")
                    .FontSize(12).Bold();

                column.Item().BorderLeft(1).BorderRight(1).BorderBottom(1).BorderColor(Colors.Black).Padding(5).Row(row =>
                {
                    row.RelativeItem().Text($"Protocolo OS: #{receipt.Protocol ?? "N/A"}").SemiBold();
                    row.RelativeItem().AlignRight().Text($"Data do Pagamento: {receipt.PaymentDate:dd/MM/yyyy HH:mm}");
                });

                column.Item().BorderLeft(1).BorderRight(1).BorderBottom(1).BorderColor(Colors.Black).Padding(5).Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("Cliente: ").SemiBold();
                        t.Span(receipt.CustomerName);
                    });
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("CPF: ").SemiBold();
                        t.Span(receipt.CustomerCpf);
                    });
                });

                column.Item().BorderLeft(1).BorderRight(1).BorderBottom(1).BorderColor(Colors.Black).Padding(5).Column(c =>
                {
                    c.Item().Text("2. EQUIPAMENTO E SERVIÇOS").Bold();
                    c.Item().PaddingTop(2).Text($"Equipamento: {receipt.Equipment} - {receipt.BrandModel}");

                    c.Item().PaddingTop(4).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.ConstantColumn(120);
                        });

                        foreach (var servico in receipt.Services)
                        {
                            table.Cell().Text($"- {servico.Name} (x{servico.Quantity})");
                            table.Cell().AlignRight().Text((servico.Price * servico.Quantity).ToString("C"));
                        }

                        if (receipt.PartsCost > 0)
                        {
                            table.Cell().Text("- Peças de Reposição");
                            table.Cell().AlignRight().Text(receipt.PartsCost.Value.ToString("C"));
                        }
                    });
                });

                column.Item().BorderLeft(1).BorderRight(1).BorderBottom(1).BorderColor(Colors.Black).Background(Colors.Green.Lighten4).Padding(5).Column(c =>
                {
                    c.Item().Row(row =>
                    {
                        row.RelativeItem().Text($"VALOR PAGO: {receipt.TotalAmount:C}").Bold().FontSize(11);
                        row.RelativeItem().AlignRight().Text($"Forma de Pagamento: {receipt.PaymentMethod}").SemiBold();
                    });
                });

                column.Item().BorderLeft(1).BorderRight(1).BorderBottom(1).BorderColor(Colors.Black).Padding(5)
                    .Text("Este documento confirma o pagamento dos valores discriminados nesta ordem de serviço.")
                    .FontSize(9);
                column.Item().PaddingTop(40).Row(row =>
                {
                    row.RelativeItem().AlignCenter().Column(c =>
                    {
                        c.Item().AlignCenter().Text("_________________________________________");
                        c.Item().AlignCenter().PaddingTop(2).Text("Assinatura do Cliente").SemiBold();
                        c.Item().AlignCenter().Text(receipt.CustomerName).FontSize(9);
                    });

                    row.RelativeItem().AlignCenter().Column(c =>
                    {
                        c.Item().AlignCenter().Text("_________________________________________");
                        c.Item().AlignCenter().PaddingTop(2).Text("WillianSuporte (Técnico Responsável)").SemiBold();
                    });
                });
            });
        }

        private void ComposeFooter(IContainer container)
        {
            container.AlignCenter().PaddingTop(10).Text(x =>
            {
                x.Span("Documento gerado eletronicamente pelo WillianSuporte. Página ");
                x.CurrentPageNumber();
                x.Span(" de ");
                x.TotalPages();
            });
        }
    }
}
