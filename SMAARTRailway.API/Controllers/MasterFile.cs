
namespace SMAARTRailway.API.Controllers
{
    using Microsoft.AspNetCore.Http;

    public class MasterFile
    {
        public string Category { get; set; } // "CAUTION_ORDER", "RUNNING_TIME", "SECTION"
        public IFormFile File { get; set; }
    }

}
