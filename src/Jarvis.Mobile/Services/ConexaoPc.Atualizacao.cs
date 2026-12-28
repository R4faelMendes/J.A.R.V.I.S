#if ANDROID
using System.Security.Cryptography;
using System.Text.Json;

namespace Jarvis.Mobile.Services;

public sealed partial class ConexaoPc
{
    internal sealed record AtualizacaoApk(Version Versao, long Bytes, string Hash, string Pc);

    private HttpClient ClienteInstalador()
    {
        if (_http?.BaseAddress is not { Scheme: "https" } url || _fabricaHandler?.Invoke() is not HttpClientHandler handler)
            throw new InvalidOperationException("Conecte-se ao PC pareado para procurar atualizações.");
        // O manifesto e o APK são públicos. Use o certificado do PC sem transmitir o token.
        handler.AllowAutoRedirect = false;
        return new HttpClient(handler) { BaseAddress = url, Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 65536 };
    }

    internal async Task<AtualizacaoApk?> ProcurarAtualizacaoAsync(CancellationToken ct)
    {
        await CarregarSeNecessarioAsync();
        var pc = IdentificadorPareamento;
        using var cliente = ClienteInstalador();
        using var doc = JsonDocument.Parse(await cliente.GetByteArrayAsync("/mobile/manifesto", ct));
        var raiz = doc.RootElement;
        if (!Version.TryParse(raiz.GetProperty("versao").GetString(), out var versao))
            throw new InvalidDataException();
        if (versao <= AppInfo.Current.Version) return null;
        foreach (var pacote in raiz.GetProperty("pacotes").EnumerateArray())
        {
            if (pacote.GetProperty("arquitetura").GetString() != "universal") continue;
            var bytes = pacote.GetProperty("bytes").GetInt64();
            var hash = pacote.GetProperty("sha256").GetString();
            if (bytes is <= 0 or > 268435456 || hash is not { Length: 64 } || !hash.All(Uri.IsHexDigit))
                throw new InvalidDataException();
            return new(versao, bytes, hash, pc);
        }
        throw new InvalidOperationException("O instalador não está disponível no PC.");
    }

    internal async Task<string> BaixarAtualizacaoAsync(AtualizacaoApk pacote, CancellationToken ct)
    {
        void ValidarPc()
        {
            ct.ThrowIfCancellationRequested();
            if (pacote.Pc != IdentificadorPareamento)
                throw new InvalidOperationException("O PC mudou. Procure a atualização novamente.");
        }
        ValidarPc();
        using var cliente = ClienteInstalador();
        using var resposta = await cliente.GetAsync("/jarvis.apk?arquitetura=universal", HttpCompletionOption.ResponseHeadersRead, ct);
        resposta.EnsureSuccessStatusCode();
        if (resposta.Content.Headers.ContentLength is long tamanho && tamanho != pacote.Bytes) throw new InvalidDataException();
        var destino = Path.Combine(FileSystem.CacheDirectory, "Jarvis.apk");
        var parcial = destino + ".part.apk";
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using var origem = await resposta.Content.ReadAsStreamAsync(ct);
            await using (var arquivo = File.Create(parcial))
            {
                var buffer = new byte[65536];
                long total = 0;
                int lidos;
                while ((lidos = await origem.ReadAsync(buffer.AsMemory(), ct)) > 0)
                {
                    total += lidos;
                    if (total > pacote.Bytes) throw new InvalidDataException();
                    hash.AppendData(buffer, 0, lidos);
                    await arquivo.WriteAsync(buffer.AsMemory(0, lidos), ct);
                }
                if (total != pacote.Bytes || !Convert.ToHexString(hash.GetHashAndReset()).Equals(pacote.Hash, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException();
            }
            ValidarPc();
            var pm = global::Android.App.Application.Context.PackageManager!;
            using var info = pm.GetPackageArchiveInfo(parcial, (global::Android.Content.PM.PackageInfoFlags)0);
            if (info?.PackageName != AppInfo.PackageName || info.VersionName != pacote.Versao.ToString() ||
                !long.TryParse(AppInfo.BuildString, out var atual) || info.VersionCode <= atual)
                throw new InvalidDataException();
            File.Move(parcial, destino, true);
            return destino;
        }
        finally { File.Delete(parcial); }
    }
}
#endif
