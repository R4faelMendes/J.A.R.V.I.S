using System.Text.Json;
using Jarvis.Core;
namespace Jarvis.Data;
/// <summary>Somente preferências explícitas. Não extrai conteúdo de conversas ou e-mails.</summary>
public sealed class MemoriaPreferencias : IMemoriaPreferencias
{
    private readonly string _arquivo;
    private readonly object _gate = new();
    private sealed record Estado(bool Ativa, Dictionary<string, string> Valores);
    private Estado _estado = new(false, new());
    public MemoriaPreferencias(string? arquivo = null)
    {
        _arquivo = arquivo ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Jarvis", "memoria-preferencias.json");
        try
        {
            var salvo = JsonSerializer.Deserialize<Estado>(File.ReadAllText(_arquivo));
            if (salvo?.Valores is not null) _estado = salvo;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
    }
    public bool Ativa { get { lock (_gate) return _estado.Ativa; } set { lock (_gate) { Persistir(_estado with { Ativa = value }); } } }
    public IReadOnlyList<PreferenciaPessoal> Listar() { lock (_gate) return _estado.Valores.OrderBy(v => v.Key).Select(v => new PreferenciaPessoal(v.Key, v.Value)).ToArray(); }
    public void Salvar(string chave, string valor)
    {
        if (string.IsNullOrWhiteSpace(chave) || chave.Length > 80 || string.IsNullOrWhiteSpace(valor) || valor.Length > 500) throw new ArgumentException("Use um nome de até 80 caracteres e um valor de até 500.");
        lock (_gate)
        {
            if (!_estado.Ativa) throw new InvalidOperationException("Ative a memória de preferências primeiro.");
            var valores = new Dictionary<string, string>(_estado.Valores) { [chave.Trim()] = valor.Trim() };
            Persistir(_estado with { Valores = valores });
        }
    }

    public void Apagar(string chave)
    {
        lock (_gate)
        {
            var valores = new Dictionary<string, string>(_estado.Valores);
            valores.Remove(chave);
            Persistir(_estado with { Valores = valores });
        }
    }

    public void Limpar() { lock (_gate) Persistir(_estado with { Valores = new() }); }

    private void Persistir(Estado proximo)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_arquivo))!);
        var temporario = _arquivo + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporario, JsonSerializer.Serialize(proximo));
            File.Move(temporario, _arquivo, true);
            _estado = proximo;
        }
        finally { File.Delete(temporario); }
    }
}
