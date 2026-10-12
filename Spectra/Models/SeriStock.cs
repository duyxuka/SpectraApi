using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Spectra.Models
{
    [Table("Spectra_SeriStock")]
    public class SeriStock
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string ProductSeri { get; set; }
        public int ProductId { get; set; }
        public Product Product { get; set; }
        public DateTime ImportDate { get; set; }   // ngày nhập
        public string BatchNote { get; set; }      // vd: Order No. VN-260701-11
        public DateTime CreatedDate { get; set; }
    }

    public class SeriStockImportDto
    {
        public int ProductId { get; set; }
        public string Range { get; set; }          // VNS2260900001~00024
        public DateTime ImportDate { get; set; }
        public string BatchNote { get; set; }
    }
}
