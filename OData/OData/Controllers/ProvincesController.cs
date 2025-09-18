using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Data;

namespace OData.Controllers
{
    public class ProvincesController : ODataController
    {
        private readonly CovidContext _context;
        public ProvincesController(CovidContext context) => _context = context;

        [EnableQuery]
        public IActionResult Get()
        {
            return Ok(_context.Provinces);
        }
    }
}