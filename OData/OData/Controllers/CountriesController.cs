using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using OData.Data;

namespace OData.Controllers
{
    public class CountriesController : ODataController
    {
        private readonly CovidContext _context;
        public CountriesController(CovidContext context) => _context = context;

        [EnableQuery]
        public IActionResult Get()
        {
            return Ok(_context.Countries);
        }
    }
}