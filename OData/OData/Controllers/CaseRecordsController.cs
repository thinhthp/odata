using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.EntityFrameworkCore;
using OData.Data;

namespace OData.Controllers
{
    public class CaseRecordsController : ODataController
    {
        private readonly CovidContext _context;
        public CaseRecordsController(CovidContext context)
        {
            _context = context;
        }

        [EnableQuery]
        public IActionResult Get()
        {
            return Ok(_context.CaseRecords);
        }
    }
}