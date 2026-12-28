using Jarvis.Ai;

namespace Jarvis.Tests;

public sealed class LoginGmailTest
{
    [Fact]
    public async Task SemContaOrientaLoginLocalSemAbrirOAuth()
    {
        var pasta = Directory.CreateTempSubdirectory();
        try
        {
            var email = new EmailImapService(pasta.FullName);
            var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => email.SincronizarAsync());
            Assert.Contains("senha de app", erro.Message);
            await Assert.ThrowsAsync<ArgumentException>(() => email.ConectarSenhaAppAsync("nome@gmail", "abcdefghijklmnop"));
            await Assert.ThrowsAsync<ArgumentException>(() => email.ConectarSenhaAppAsync("nome@gmail.com", "curta"));
            Assert.False(email.Conectado);
            Assert.False(File.Exists(Path.Combine(pasta.FullName, "gmail-imap.dpapi")));
        }
        finally { pasta.Delete(true); }
    }
}
