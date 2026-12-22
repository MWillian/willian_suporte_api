using WillianSuporte.Communication.Requests.ServiceRequest;
using WillianSuporte.Communication.Responses.ServiceRequest;
using WillianSuporte.Domain.DTOs;
using WillianSuporte.Domain.Entities;
using WillianSuporte.Domain.Enums;
using DomainServiceRequestFilters = WillianSuporte.Domain.Repositories.Filters.ServiceRequestFilters;


namespace WillianSuporte.Application.Mappers
{
    public static class ServiceRequestMapper
    {
        public static ResponseCreateServiceRequest ToResponseCreateServiceRequest(ServiceRequest serviceRequest)
        {
            return new ResponseCreateServiceRequest
            {
                Id = serviceRequest.Id,
                Protocol = serviceRequest.Protocol,
                UserId = serviceRequest.UserId,
                Status = (int)serviceRequest.Status,
                CreatedAt = serviceRequest.CreatedAt,
                EquipmentType = (int)serviceRequest.EquipmentType,
                BrandModel = serviceRequest.BrandModel,
                ReportedProblem = serviceRequest.ReportedProblem,
                RequiresPickup = serviceRequest.RequiresPickup,
                PickupAddress = ToResponsePickupAddress(serviceRequest.PickupAddress),
                ServiceIds = serviceRequest.Items.Select(item => item.MaintenanceServiceId).ToList(),
            };
        }

        public static ResponseGetServiceRequest ToResponseGetServiceRequest(ServiceRequest serviceRequest)
        {
            return new ResponseGetServiceRequest
            {
                Id = serviceRequest.Id,
                Protocol = serviceRequest.Protocol,
                UserId = serviceRequest.UserId,
                Status = serviceRequest.Status,
                CreatedAt = serviceRequest.CreatedAt,
                EquipmentType = serviceRequest.EquipmentType,
                BrandModel = serviceRequest.BrandModel,
                ReportedProblem = serviceRequest.ReportedProblem,
                RequiresPickup = serviceRequest.RequiresPickup,
                PickupAddress = ToResponsePickupAddress(serviceRequest.PickupAddress),
                TechnicalDiagnosis = serviceRequest.TechnicalDiagnosis,
                PartsCost = serviceRequest.PartsCost,
                RequiresDownPayment = serviceRequest.RequiresDownPayment,
                ServiceIds = serviceRequest.Items.Select(item => item.MaintenanceServiceId).ToList(),
                AcceptedAt = serviceRequest.AcceptedAt,
                PaymentMethod = serviceRequest.IsPaid ? serviceRequest.PaymentMethod : null,
                PaymentDate = serviceRequest.PaymentDate,
                PaymentStatusRecordedAt = serviceRequest.PaymentStatusRecordedAt
            };
        }

        public static Communication.Responses.PagedResult<ResponseGetServiceRequest> ToResponseGetServiceRequests(PagedResult<ServiceRequest> serviceRequests)
        {
            var responseItems = serviceRequests.Items.Select(ToResponseGetServiceRequest).ToList();
            return new Communication.Responses.PagedResult<ResponseGetServiceRequest>(responseItems, serviceRequests.TotalCount, serviceRequests.CurrentPage, serviceRequests.PageSize);
        }

        public static ResponseUpdateServiceRequest ToResponseUpdateServiceRequest(ServiceRequest serviceRequest)
        {
            return new ResponseUpdateServiceRequest
            {
                Id = serviceRequest.Id,
                Protocol = serviceRequest.Protocol,
                UserId = serviceRequest.UserId,
                Status = serviceRequest.Status,
                CreatedAt = serviceRequest.CreatedAt,
                EquipmentType = serviceRequest.EquipmentType,
                BrandModel = serviceRequest.BrandModel,
                ReportedProblem = serviceRequest.ReportedProblem,
                RequiresPickup = serviceRequest.RequiresPickup,
                PickupAddress = ToResponsePickupAddress(serviceRequest.PickupAddress),
                TechnicalDiagnosis = serviceRequest.TechnicalDiagnosis,
                PartsCost = serviceRequest.PartsCost,
                RequiresDownPayment = serviceRequest.RequiresDownPayment,
                ServiceIds = serviceRequest.Items.Select(item => item.MaintenanceServiceId).ToList()
            };
        }

        public static ServiceRequest ToServiceRequest(
            RequestCreateServiceRequest request,
            Guid userId,
            MaintenanceService selectedService)
        {
            var serviceRequest = new ServiceRequest(
                userId,
                (EquipmentType)request.EquipmentType,
                request.BrandModel,
                request.ReportedProblem,
                request.RequiresPickup,
                request.RequiresPickup
                    ? new Domain.ValueObjects.Address(
                        request.PickupLogradouro!,
                        request.PickupNumero!,
                        request.PickupBairro!,
                        request.PickupCidade!,
                        request.PickupEstado!,
                        request.PickupCep!)
                    : null
            );
            serviceRequest.AddItems([
                new ServiceRequestItem(
                    selectedService.Id,
                    selectedService.Name,
                    selectedService.Category,
                    selectedService.Price)
            ]);
            return serviceRequest;
        }
        public static DomainServiceRequestFilters MapToDomainFilters(RequestGetServiceRequests filters)
        {
            return new DomainServiceRequestFilters
            {
                Status = filters.Status,
                CreatedAt = filters.CreatedAt,
                Protocol = filters.Protocol,
                EquipmentType = filters.EquipmentType,
                PartsCost = filters.PartsCost,
                Page = filters.Page,
                PageSize = filters.PageSize,
                SortBy = filters.SortBy,
                SortDirection = filters.SortDirection
            };
        }

        public static List<ResponseServiceRequestHistory> ToResponseServiceRequestHistoryList(List<ServiceRequestHistory> history)
        {
            return new List<ResponseServiceRequestHistory>(history.Select(h => new ResponseServiceRequestHistory
            {
                Status = h.Status,
                Description = h.Description ?? string.Empty,
                CreatedAt = h.CreatedAt
            }));
        }

        public static ServiceRequestReportDto ToServiceRequestDto(
            ResponseGetServiceRequest serviceRequestResponse,
            List<ServiceRequestItem> items,
            User user,
            Domain.ValueObjects.Address? pickupAddress)
        {
            return new ServiceRequestReportDto
            {
                Protocol = serviceRequestResponse.Protocol,
                CreatedAt = serviceRequestResponse.CreatedAt,
                Equipment = serviceRequestResponse.EquipmentType,
                BrandModel = serviceRequestResponse.BrandModel,
                ReportedProblem = serviceRequestResponse.ReportedProblem,
                RequiresPickup = serviceRequestResponse.RequiresPickup,
                PickupAddress = pickupAddress,
                TechnicalDiagnosis = serviceRequestResponse.TechnicalDiagnosis,
                AcceptedAt = serviceRequestResponse.AcceptedAt,
                PartsCost = serviceRequestResponse.PartsCost,
                CustomerCpf = user.CPF?.Number ?? string.Empty,
                CustomerEmail = user.Email,
                CustomerName = user.Name,
                CustomerPhone = user.PhoneNumber?.Number ?? string.Empty,
                Services = ToMaintenanceServiceItemDtoList(items),
                Status = serviceRequestResponse.Status
            };
        }
        public static List<MaintenanceServiceItemDto> ToMaintenanceServiceItemDtoList(List<ServiceRequestItem> items)
        {
            return items.Select(item => new MaintenanceServiceItemDto
            {
                Name = item.ServiceName,
                Price = item.UnitPrice,
                Quantity = item.Quantity
            }).ToList();
        }
        public static ReceiptReportDto ToReceiptReportDto(
            ResponseGetServiceRequest serviceRequestResponse,
            List<ServiceRequestItem> items,
            User user,
            PaymentMethod paymentMethod)
        {
            decimal servicesTotal = items.Sum(item => item.UnitPrice * item.Quantity);
            decimal? totalAmount = servicesTotal + serviceRequestResponse.PartsCost;

            return new ReceiptReportDto
            {
                Protocol = serviceRequestResponse.Protocol,
                PaymentDate = serviceRequestResponse.PaymentDate!.Value,
                Equipment = serviceRequestResponse.EquipmentType,
                BrandModel = serviceRequestResponse.BrandModel,
                PartsCost = serviceRequestResponse.PartsCost,
                CustomerCpf = user.CPF?.Number ?? string.Empty,
                CustomerName = user.Name,
                Services = ToMaintenanceServiceItemDtoList(items),
                TotalAmount = totalAmount,
                PaymentMethod = paymentMethod
            };
        }

        private static ResponsePickupAddress? ToResponsePickupAddress(Domain.ValueObjects.Address? address)
        {
            if (address is null)
                return null;

            return new ResponsePickupAddress
            {
                Logradouro = address.Logradouro,
                Numero = address.Numero,
                Bairro = address.Bairro,
                Cidade = address.Cidade,
                Estado = address.Estado,
                Cep = address.Cep
            };
        }
    }
}
