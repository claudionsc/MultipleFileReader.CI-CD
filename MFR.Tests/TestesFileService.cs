using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using MultipleFileReader.Services;

namespace MFR.Tests;

public class TestesFileService
{
    private readonly FileService _servico = new();

    [Fact]
    public void LerArquivo_CalculaSha256EMetadadosEsperados()
    {
        var arquivo = CriarArquivoFalso("exemplo.txt", Encoding.UTF8.GetBytes("abc"), "text/plain");

        var resultado = _servico.ReadFile([arquivo]).Single();

        Assert.Equal("exemplo.txt", resultado.Name);
        Assert.Equal("text/plain", resultado.Type);
        Assert.Equal("0.00 KB", resultado.Size);
        Assert.Equal("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD", resultado.Hash);
    }

    [Fact]
    public void LerArquivo_FormataTamanhoEModificacaoIndependenteDaCultura()
    {
        var culturaOriginal = CultureInfo.CurrentCulture;
        var culturaUiOriginal = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
            CultureInfo.CurrentUICulture = new CultureInfo("pt-BR");

            var arquivo = CriarArquivoFalso("grande.bin", new byte[1536], "application/octet-stream");
            var antes = DateTime.Now.AddSeconds(-1);

            var resultado = _servico.ReadFile([arquivo]).Single();

            var depois = DateTime.Now.AddSeconds(1);

            Assert.Equal("1.50 KB", resultado.Size);
            Assert.True(DateTime.TryParseExact(
                resultado.Modified,
                "yyyy-MM-dd HH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var modificado));
            Assert.InRange(modificado, antes, depois);
        }
        finally
        {
            CultureInfo.CurrentCulture = culturaOriginal;
            CultureInfo.CurrentUICulture = culturaUiOriginal;
        }
    }

    [Fact]
    public void LerArquivo_PreservaOrdemDeEntrada()
    {
        var arquivos = Enumerable.Range(1, 5)
            .Select(indice => CriarArquivoFalso($"Arquivo {indice}.txt", Encoding.UTF8.GetBytes($"conteudo {indice}")))
            .ToList();

        var resultado = _servico.ReadFile(arquivos).Select(arquivo => arquivo.Name).ToList();

        Assert.Equal(arquivos.Select(arquivo => arquivo.FileName), resultado);
    }

    [Fact]
    public void LerArquivosEmParalelo_PreservaOrdemDeEntrada()
    {
        var arquivos = Enumerable.Range(1, 100)
            .Select(indice => CriarArquivoFalso($"Arquivo {indice}.txt", Encoding.UTF8.GetBytes($"conteudo {indice}")))
            .ToList();

        var resultado = _servico.ReadFilesAConcurrent(arquivos).Select(arquivo => arquivo.Name).ToList();

        Assert.Equal(arquivos.Select(arquivo => arquivo.FileName), resultado);
    }

    [Fact]
    public void LerArquivosEmParalelo_RetornaMesmosResultadosQueSequencial()
    {
        var arquivos = Enumerable.Range(1, 100)
            .Select(indice => CriarArquivoFalso($"Arquivo {indice}.txt", Encoding.UTF8.GetBytes($"conteudo {indice}")))
            .ToList();

        var sequencial = _servico.ReadFile(arquivos).ToList();
        var paralelo = _servico.ReadFilesAConcurrent(arquivos).ToList();

        Assert.Equal(sequencial.Count, paralelo.Count);
        for (var indice = 0; indice < sequencial.Count; indice++)
        {
            Assert.Equal(sequencial[indice].Name, paralelo[indice].Name);
            Assert.Equal(sequencial[indice].Hash, paralelo[indice].Hash);
            Assert.Equal(sequencial[indice].Size, paralelo[indice].Size);
            Assert.Equal(sequencial[indice].Type, paralelo[indice].Type);
        }
    }

    private static IFormFile CriarArquivoFalso(string nome, byte[] conteudo, string tipoConteudo = "text/plain")
    {
        return new FormFile(new MemoryStream(conteudo), 0, conteudo.Length, "files", nome)
        {
            Headers = new HeaderDictionary(),
            ContentType = tipoConteudo
        };
    }
}
