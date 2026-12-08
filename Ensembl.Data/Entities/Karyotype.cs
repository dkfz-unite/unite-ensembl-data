using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ensembl.Data.Entities;

[Table("karyotype")]
public class Karyotype
{
    [Column("karyotype_id")]
    [Key]
    public int KaryotypeId { get; set; }

    [Column("seq_region_id")]
    public int SeqRegionId { get; set; }

    [Column("seq_region_start")]
    public int SeqRegionStart { get; set; }

    [Column("seq_region_end")]
    public int SeqRegionEnd { get; set; }

    [Column("band")]
    public string Band { get; set; }

    [Column("stain")]
    public string Stain { get; set; }


    [ForeignKey(nameof(SeqRegionId))]
    public virtual SeqRegion SeqRegion { get; set; }
}
