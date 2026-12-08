using Ensembl.Data.Models;
using Ensembl.Data.Services.Configuration.Constants;
using Microsoft.EntityFrameworkCore;

namespace Ensembl.Data.Services;

public class ChromosomeService
{
    /// <summary>
    /// Karyotype stain of the centromere bands.
    /// </summary>
    private const string CentromereStain = "acen";

    private readonly EnsemblDbContext _dbContext;


    public ChromosomeService(EnsemblDbContext dbContext)
    {
        _dbContext = dbContext;
    }


    /// <summary>
    /// Gets chromosomes of the genome build with their lengths and centromeres, ordered from 1 to MT.
    /// </summary>
    /// <returns>Array of chromosomes.</returns>
    public Chromosome[] GetAll()
    {
        var coordSystemIds = _dbContext.GetCoordSystemIds();
        var chromosomeNames = GenomeSettings.ChromosomeNames;

        var regions = _dbContext.SeqRegions.AsNoTracking()
            .Where(entity => coordSystemIds.Contains(entity.CoordSystemId))
            .Where(entity => chromosomeNames.Contains(entity.Name))
            .ToArray();

        var regionIds = regions.Select(region => region.SeqRegionId).ToArray();

        var centromereBands = _dbContext.Karyotypes.AsNoTracking()
            .Where(entity => regionIds.Contains(entity.SeqRegionId))
            .Where(entity => entity.Stain == CentromereStain)
            .ToArray();

        return chromosomeNames
            .Select(name => regions.FirstOrDefault(region => region.Name == name))
            .Where(region => region != null)
            .Select(region => new Chromosome(region, centromereBands.Where(band => band.SeqRegionId == region.SeqRegionId).ToArray()))
            .ToArray();
    }
}
