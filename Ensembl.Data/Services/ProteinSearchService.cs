using System.Linq.Expressions;
using Ensembl.Data.Entities.Constants;
using Ensembl.Data.Models;
using Ensembl.Data.Services.Configuration.Constants;
using Microsoft.EntityFrameworkCore;

namespace Ensembl.Data.Services;

public class ProteinSearchService
{
    private const string ReadthroughAttributeCode = "readthrough_tra";
    private const string NumResiduesAttributeCode = "NumResidues";

    private readonly EnsemblDbContext _dbContext;


    public ProteinSearchService(EnsemblDbContext dbContext)
    {
        _dbContext = dbContext;
    }


    /// <summary>
    /// Finds protein by Ensembl stable identifier.
    /// </summary>
    /// <param name="id">Stable identifier</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Found protein.</returns>
    /// <exception cref="ArgumentException"></exception>
    public Protein Find(string id, bool expand = false)
    {
        if (string.IsNullOrEmpty(id))
        {
            throw new ArgumentException("Protein id is missing.", nameof(id));
        }

        var entity = GetById(id).FirstOrDefault();

        if (entity == null)
        {
            return null;
        }

        var objectXref = GetProteinObjectXrefQuery().FirstOrDefault(e => e.EnsemblId == entity.TranslationId);

        return Convert(entity, objectXref, expand);
    }

    /// <summary>
    /// Finds proteins by their stable identifiers.
    /// </summary>
    /// <param name="ids">Stable identifiers list</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Array of found proteins.</returns>
    /// <exception cref="ArgumentException"></exception>
    public Protein[] Find(IEnumerable<string> ids, bool expand = false)
    {
        if (ids == null)
        {
            throw new ArgumentException("Protein ids are missing", nameof(ids));
        }

        var entities = GetQuery().Where(e => ids.Contains(e.StableId)).ToArray();

        var entityIds = entities.Select(e => e.TranslationId).ToArray();

        // A protein has many cross-references (UniProt, RefSeq, PDB, GO, ...). Like the
        // single lookup, use the one from the highest-priority external database: first
        // pick its id from a light projection, then load only those cross-references.
        var objectXrefIds = GetProteinObjectXrefQuery()
            .Where(e => entityIds.Contains(e.EnsemblId))
            .Select(e => new { e.ObjectXrefId, e.EnsemblId })
            .AsEnumerable()
            .GroupBy(e => e.EnsemblId)
            .Select(group => group.First().ObjectXrefId)
            .ToArray();

        var objectXrefs = _dbContext.ObjectXrefs
            .Include(e => e.Xref.ExternalDb)
            .Where(e => objectXrefIds.Contains(e.ObjectXrefId))
            .ToDictionary(e => e.EnsemblId);

        // Proteins without cross-references get none, as in the single lookup.
        return entities.Select(entity => Convert(entity, objectXrefs.GetValueOrDefault(entity.TranslationId), expand)).ToArray();
    }


    /// <summary>
    /// Finds protein by symbol.
    /// </summary>
    /// <param name="symbol">Symbol</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Found protein.</returns>
    /// <exception cref="ArgumentException"></exception>
    public Protein FindByName(string symbol, bool expand = false)
    {
        if (string.IsNullOrEmpty(symbol))
        {
            throw new ArgumentException("Protein symbol is missing.", nameof(symbol));
        }

        return FindViaXrefs(e => e.Xref.DisplayLabel == symbol, c => c.Symbol, expand).FirstOrDefault();
    }

    /// <summary>
    /// Finds proteins by their symbols.
    /// </summary>
    /// <param name="symbols">Symbols list</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Array of found proteins.</returns>
    /// <exception cref="ArgumentException"></exception>
    public Protein[] FindByName(IEnumerable<string> symbols, bool expand = false)
    {
        if (symbols == null)
        {
            throw new ArgumentException("Protein symbols are missing.", nameof(symbols));
        }

        return FindViaXrefs(e => symbols.Contains(e.Xref.DisplayLabel), c => c.Symbol, expand);
    }


    /// <summary>
    /// Finds protein by accession.
    /// </summary>
    /// <param name="accession">Accession</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Found protein.</returns>
    /// <exception cref="ArgumentException"></exception>
    public Protein FindByAccession(string accession, bool expand = false)
    {
        if (string.IsNullOrEmpty(accession))
        {
            throw new ArgumentException("Protein accession is missing.", nameof(accession));
        }

        return FindViaXrefs(e => e.Xref.DbprimaryAcc == accession, c => c.Accession, expand).FirstOrDefault();
    }

    /// <summary>
    /// Finds proteins by their accessions.
    /// </summary>
    /// <param name="accessions">Accessions list</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Array of found proteins.</returns>
    /// <exception cref="ArgumentException"></exception>
    public Protein[] FindByAccession(IEnumerable<string> accessions, bool expand = false)
    {
        if (accessions == null)
        {
            throw new ArgumentException("Protein accessions are missing.", nameof(accessions));
        }

        return FindViaXrefs(e => accessions.Contains(e.Xref.DbprimaryAcc), c => c.Accession, expand);
    }

    internal Protein Get(int id, bool expand = false)
    {
        var entity = GetByTranslationId(id).FirstOrDefault();

        var objectXref = GetProteinObjectXrefQuery().FirstOrDefault(e => e.EnsemblId == id);

        return Convert(entity, objectXref, expand);
    }


    private IQueryable<Entities.Translation> GetById(string id)
    {
        return GetQuery().Where(entity => entity.StableId == id);
    }

    private IQueryable<Entities.Translation> GetByTranslationId(int id)
    {
        return GetQuery().Where(entity => entity.TranslationId == id);
    }

    private IQueryable<Entities.Translation> GetQuery()
    {
        var coordSystemIds = _dbContext.GetCoordSystemIds();
        var chromosomeNames = GenomeSettings.ChromosomeNames;
        
        return _dbContext.Translations
            .Include(e => e.Transcript.SeqRegion)
            .Include(e => e.StartExon)
            .Include(e => e.EndExon)
            .Where(e => coordSystemIds.Contains(e.Transcript.SeqRegion.CoordSystemId))
            .Where(e => chromosomeNames.Contains(e.Transcript.SeqRegion.Name));
    }

    /// <summary>
    /// Cross-references of proteins in the order used to pick one per protein: highest
    /// external database priority first. Several can share the top priority (predicted
    /// RefSeq or TrEMBL entries), so ties are broken by id to make every lookup by protein
    /// (single, bulk and the protein embedded in a transcript) pick the same one.
    /// </summary>
    private IQueryable<Entities.ObjectXref> GetProteinObjectXrefQuery()
    {
        return _dbContext.ObjectXrefs
            .Include(e => e.Xref.ExternalDb)
            .OrderByDescending(e => e.Xref.ExternalDb.Priority)
            .ThenBy(e => e.ObjectXrefId)
            .Where(e => e.EnsemblObjectType == ObjectType.Protein);
    }

    /// <summary>
    /// Finds one protein per accession or symbol. An accession (or symbol) can point to
    /// several proteins: isoforms of one gene, or copies of the same protein in several genes
    /// (paralog families, X/Y pseudoautosomal copies, readthrough genes). Only proteins on the
    /// supported chromosomes are considered; among them the pick is:
    /// 1. the cross-reference from the highest-priority external database;
    /// 2. a gene that is not a readthrough gene;
    /// 3. the gene with the lowest stable id (the original gene is older than its copies);
    /// 4. the gene's canonical protein (canonical transcript), otherwise the lowest
    ///    cross-reference id.
    /// The same rules apply to both genome builds. The candidates are read in one light
    /// query; the pick happens in memory (MySQL 5.6 has no window functions), then only the
    /// picked proteins and cross-references are loaded.
    /// </summary>
    /// <param name="predicate">Filter on the cross-reference (accession or symbol).</param>
    /// <param name="key">The value requested: accession or symbol of the candidate.</param>
    /// <param name="expand">Include child entries</param>
    /// <returns>Array of found proteins, one per requested value that matched.</returns>
    private Protein[] FindViaXrefs(Expression<Func<Entities.ObjectXref, bool>> predicate, Func<XrefCandidate, string> key, bool expand = false)
    {
        var coordSystemIds = _dbContext.GetCoordSystemIds();
        var chromosomeNames = GenomeSettings.ChromosomeNames;

        var candidates = _dbContext.ObjectXrefs
            .Where(e => e.EnsemblObjectType == ObjectType.Protein)
            .Where(predicate)
            .Join(_dbContext.Translations, e => e.EnsemblId, e => e.TranslationId, (objectXref, translation) => new { objectXref, translation })
            .Where(e => coordSystemIds.Contains(e.translation.Transcript.SeqRegion.CoordSystemId))
            .Where(e => chromosomeNames.Contains(e.translation.Transcript.SeqRegion.Name))
            .Select(e => new XrefCandidate
            {
                ObjectXrefId = e.objectXref.ObjectXrefId,
                Priority = e.objectXref.Xref.ExternalDb.Priority,
                Accession = e.objectXref.Xref.DbprimaryAcc,
                Symbol = e.objectXref.Xref.DisplayLabel,
                TranslationId = e.translation.TranslationId,
                GeneStableId = e.translation.Transcript.Gene.StableId,
                IsGeneCanonical = e.translation.Transcript.Gene.CanonicalTranscriptId == e.translation.TranscriptId,
                IsReadthrough = _dbContext.TranscriptAttribs.Any(attribute => attribute.TranscriptId == e.translation.TranscriptId && attribute.AttribType.Code == ReadthroughAttributeCode)
            })
            .ToArray();

        var picks = candidates
            .GroupBy(key, StringComparer.OrdinalIgnoreCase)
            .Select(Pick)
            .DistinctBy(candidate => candidate.TranslationId)
            .ToArray();

        if (picks.Length == 0)
        {
            return [];
        }

        var objectXrefIds = picks.Select(candidate => candidate.ObjectXrefId).ToArray();
        var translationIds = picks.Select(candidate => candidate.TranslationId).ToArray();

        var objectXrefs = _dbContext.ObjectXrefs
            .Include(e => e.Xref.ExternalDb)
            .Where(e => objectXrefIds.Contains(e.ObjectXrefId))
            .ToDictionary(e => e.ObjectXrefId);

        var entities = GetQuery()
            .Where(e => translationIds.Contains(e.TranslationId))
            .ToDictionary(e => e.TranslationId);

        return picks
            .Select(candidate => Convert(entities[candidate.TranslationId], objectXrefs[candidate.ObjectXrefId], expand))
            .ToArray();
    }

    private static XrefCandidate Pick(IEnumerable<XrefCandidate> candidates)
    {
        var readthroughGenes = candidates
            .Where(candidate => candidate.IsReadthrough)
            .Select(candidate => candidate.GeneStableId)
            .ToHashSet();

        return candidates
            .OrderByDescending(candidate => candidate.Priority)
            .ThenBy(candidate => readthroughGenes.Contains(candidate.GeneStableId))
            .ThenBy(candidate => candidate.GeneStableId ?? string.Empty, StringComparer.Ordinal)
            .ThenByDescending(candidate => candidate.IsGeneCanonical)
            .ThenBy(candidate => candidate.ObjectXrefId)
            .First();
    }

    private record XrefCandidate
    {
        public int ObjectXrefId { get; init; }
        public int Priority { get; init; }
        public string Accession { get; init; }
        public string Symbol { get; init; }
        public int TranslationId { get; init; }
        public string GeneStableId { get; init; }
        public bool IsGeneCanonical { get; init; }
        public bool IsReadthrough { get; init; }
    }

    private Protein Convert(Entities.Translation entity, Entities.ObjectXref objectXref, bool expand = false)
    {
        if (entity != null)
        {
            var protein = new Protein(entity, objectXref);

            protein.Length = GetProteinLength(entity);

            if (expand)
            {
                protein.Features = GetProteinFeatures(entity);
            }

            return protein;
        }
        else
        {
            return null;
        }
    }

    /// <summary>
    /// Retrieves number of amino acids in a protein from Ensembl's <c>NumResidues</c>
    /// translation attribute, present for every translation in both genome builds. It equals
    /// the length of the translated sequence (stop codon excluded), including proteins coded
    /// by a single exon and incomplete proteins without a stop codon.
    /// </summary>
    /// <param name="entity">Translation</param>
    /// <returns>Protein length in amino acids, 0 if the attribute is missing.</returns>
    private int GetProteinLength(Entities.Translation entity)
    {
        var value = _dbContext.TranslationAttribs
            .AsNoTracking()
            .Where(e => e.TranslationId == entity.TranslationId)
            .Where(e => e.AttribType.Code == NumResiduesAttributeCode)
            .Select(e => e.Value)
            .FirstOrDefault();

        return int.TryParse(value, out var length) ? length : 0;
    }

    /// <summary>
    /// Retrieves pfam features of a protein.
    /// </summary>
    /// <param name="entity">Translation</param>
    /// <returns>Array of pfam protein features.</returns>
    private ProteinFeature[] GetProteinFeatures(Entities.Translation entity)
    {
        return _dbContext.ProteinFeatures
            .Where(e => e.TranslationId == entity.TranslationId)
            .Where(e => e.HitName.StartsWith("PF"))
            .Select(e => new ProteinFeature(e))
            .ToArray();
    }
}
