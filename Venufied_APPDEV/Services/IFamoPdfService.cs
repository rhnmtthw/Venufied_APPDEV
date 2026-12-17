using Venufied_APPDEV.Models;

namespace Venufied_APPDEV.Services
{
    public interface IFamoPdfService
    {
        byte[] GenerateFamoPacketPdf(Booking booking);
    }
}