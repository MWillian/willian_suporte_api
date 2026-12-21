using WillianSuporte.Domain.DTOs;

namespace WillianSuporte.Domain.PdfGenerator
{
    public interface IOrderServiceReportGenerator
    {
        byte[] GenerateOrderServicePdf(ServiceRequestReportDto serviceRequest);
    }
}
