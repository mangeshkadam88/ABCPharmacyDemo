using Microsoft.AspNetCore.Mvc;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SalesController : ControllerBase
    {
        private readonly JsonFileRepository<SaleRecord> _salesRepo;
        private readonly JsonFileRepository<Medicine> _medicinesRepo;

        public SalesController(JsonFileRepository<SaleRecord> salesRepo, JsonFileRepository<Medicine> medicinesRepo)
        {
            _salesRepo = salesRepo;
            _medicinesRepo = medicinesRepo;
        }

        // GET api/sales
        [HttpGet]
        public ActionResult<IEnumerable<SaleRecord>> GetAll()
        {
            return Ok(_salesRepo.GetAll().OrderByDescending(s => s.SaleDate));
        }

        // POST api/sales
        // Records a sale, decrements the medicine's stock quantity, and stores the sale record.
        [HttpPost]
            public ActionResult<SaleRecord> Create([FromBody] SaleRequest request)
            {
            if (request.QuantitySold <= 0)
            {
                return BadRequest("Quantity sold must be greater than zero.");
            }

            // Update the medicine's stock first, inside its own lock.
            string? error = null;
            Medicine? medicineSnapshot = null;

            _medicinesRepo.Update(list =>
            {
                var medicine = list.FirstOrDefault(m => m.Id == request.MedicineId);
                if (medicine == null)
                {
                    error = "Medicine not found.";
                    return false;
                }
                if (medicine.Quantity < request.QuantitySold)
                {
                    error = $"Insufficient stock. Only {medicine.Quantity} unit(s) available.";
                    return false;
                }

                medicine.Quantity -= request.QuantitySold;
                medicineSnapshot = medicine;
                return true;
            });

            if (error != null || medicineSnapshot == null)
            {
                return BadRequest(error);
            }

            var saleRecord = new SaleRecord
            {
                MedicineId = medicineSnapshot.Id,
                MedicineName = medicineSnapshot.FullName,
                QuantitySold = request.QuantitySold,
                UnitPrice = medicineSnapshot.Price,
                TotalAmount = medicineSnapshot.Price * request.QuantitySold,
                SaleDate = DateTime.UtcNow
            };

            _salesRepo.Update(list =>
            {
                list.Add(saleRecord);
                return saleRecord;
            });

            return CreatedAtAction(nameof(GetAll), saleRecord);
        }
    }
}
