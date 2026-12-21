using WillianSuporte.Domain.DTOs;

namespace WillianSuporte.Domain.PdfGenerator
{
    public interface IReceiptReportGenerator
    {
        byte[] GenerateReceiptPdf(ReceiptReportDto receiptData);
    }
}
