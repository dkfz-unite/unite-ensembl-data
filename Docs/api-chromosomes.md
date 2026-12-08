# Ensembl Chromosomes API

Lists the chromosomes of a genome build with their lengths and centromere
positions. Composer uses it to lay out the genomic profile.

Routes use `{genome}` equal to `grch37` or `grch38`. The same route without the
`/{genome}` segment is a direct alias for GRCh37.

## Endpoints

| Method | Route | Description |
| --- | --- | --- |
| `GET` | `/api/{genome}/chromosomes` | List chromosomes 1-22, X, Y and MT in this order. |

Example:

```http
GET /api/grch38/chromosomes
```

```json
[
  {
    "name": "1",
    "length": 248956422,
    "centromere": {
      "start": 121700001,
      "end": 125100000
    }
  }
]
```

| Field | Description |
| --- | --- |
| `name` | Chromosome name as used by Ensembl (`1`-`22`, `X`, `Y`, `MT`). |
| `length` | Chromosome length in base pairs, from the `seq_region` table. |
| `centromere` | 1-based inclusive span of the karyotype bands stained `acen`, from the `karyotype` table; `null` when the chromosome has none (MT). The short arm (p) lies before it, the long arm (q) after it. |

The `karyotype` table has to be imported for both builds; see the setup in
[unite-env/applications/unite-ensembl-data](https://github.com/dkfz-unite/unite-env/tree/main/applications/unite-ensembl-data).
Without it, all chromosomes are returned without centromeres.
