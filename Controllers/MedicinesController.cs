using Microsoft.AspNetCore.Mvc;
using PharmacyApp.Models;
using PharmacyApp.Services;

namespace PharmacyApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MedicinesController : ControllerBase
    {
        private readonly JsonFileRepository<Medicine> _repo;

        public MedicinesController(JsonFileRepository<Medicine> repo)
        {
            _repo = repo;
        }

        // GET api/medicines?query=para
        [HttpGet]
        public ActionResult<IEnumerable<Medicine>> GetAll([FromQuery] string? query)
        {
            var medicines = _repo.GetAll();

            if (!string.IsNullOrWhiteSpace(query))
            {
                medicines = medicines
                    .Where(m =>
                        m.FullName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        m.Brand.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                        (m.Notes ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            return Ok(medicines.OrderBy(m => m.FullName));
        }

        // GET api/medicines/{id}
        [HttpGet("{id:guid}")]
        public ActionResult<Medicine> GetById(Guid id)
        {
            var medicine = _repo.GetAll().FirstOrDefault(m => m.Id == id);
            if (medicine == null) return NotFound();
            return Ok(medicine);
        }

        // POST api/medicines
        [HttpPost]
        public ActionResult<Medicine> Create([FromBody] Medicine medicine)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            medicine.Id = Guid.NewGuid();

            _repo.Update(list =>
            {
                list.Add(medicine);
                return medicine;
            });

            return CreatedAtAction(nameof(GetById), new { id = medicine.Id }, medicine);
        }

        // PUT api/medicines/{id}
        [HttpPut("{id:guid}")]
        public IActionResult Update(Guid id, [FromBody] Medicine updated)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var found = _repo.Update(list =>
            {
                var existing = list.FirstOrDefault(m => m.Id == id);
                if (existing == null) return false;

                existing.FullName = updated.FullName;
                existing.Notes = updated.Notes;
                existing.ExpiryDate = updated.ExpiryDate;
                existing.Quantity = updated.Quantity;
                existing.Price = updated.Price;
                existing.Brand = updated.Brand;
                return true;
            });

            return found ? NoContent() : NotFound();
        }

        // DELETE api/medicines/{id}
        [HttpDelete("{id:guid}")]
        public IActionResult Delete(Guid id)
        {
            var removed = _repo.Update(list => list.RemoveAll(m => m.Id == id) > 0);
            return removed ? NoContent() : NotFound();
        }
    }
}
