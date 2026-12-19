using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IReceiptReprintRepository
{
    ReceiptReprint Add(ReceiptReprint reprint);
    IReadOnlyCollection<ReceiptReprint> GetAll();
}
