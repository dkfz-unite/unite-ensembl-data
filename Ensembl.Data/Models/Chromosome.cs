namespace Ensembl.Data.Models;

public record Chromosome
{
    public string Name { get; set; }
    public int Length { get; set; }
    public Centromere Centromere { get; set; }


    public Chromosome(Entities.SeqRegion entity, Entities.Karyotype[] centromereBands)
    {
        Name = entity.Name;
        Length = entity.Length;
        Centromere = centromereBands.Length > 0 ? new Centromere(centromereBands) : null;
    }
}

public record Centromere
{
    public int Start { get; set; }
    public int End { get; set; }


    public Centromere(Entities.Karyotype[] bands)
    {
        Start = bands.Min(band => band.SeqRegionStart);
        End = bands.Max(band => band.SeqRegionEnd);
    }
}
