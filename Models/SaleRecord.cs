namespace PharmacyApp.Models
{
    public class SaleRecord
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public Guid MedicineId { get; set; }

        public string MedicineName { get; set; } = string.Empty;

        public int QuantitySold { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal TotalAmount { get; set; }

        public DateTime SaleDate { get; set; } = DateTime.UtcNow;
    }

    // DTO used when the client records a sale - only needs medicine id + quantity
    public class SaleRequest
    {
        public Guid MedicineId { get; set; }
        public int QuantitySold { get; set; }
    }
}
