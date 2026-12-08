using Ensembl.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace Ensembl.Data.Web.Controllers;

public abstract class ChromosomesControllerBase : Controller
{
    private readonly ChromosomeService _chromosomeService;


    protected ChromosomesControllerBase(EnsemblDbContext dbContext)
    {
        _chromosomeService = new ChromosomeService(dbContext);
    }


    [HttpGet]
    public IActionResult GetAll()
    {
        var models = _chromosomeService.GetAll();

        return Json(models);
    }
}

[Route("api/chromosomes")]
[Route("api/grch37/chromosomes")]
public sealed class Chromosomes37Controller : ChromosomesControllerBase
{
    public Chromosomes37Controller(EnsemblDbContext37 dbContext) : base(dbContext)
    {
    }
}

[Route("api/grch38/chromosomes")]
public sealed class Chromosomes38Controller : ChromosomesControllerBase
{
    public Chromosomes38Controller(EnsemblDbContext38 dbContext) : base(dbContext)
    {
    }
}
