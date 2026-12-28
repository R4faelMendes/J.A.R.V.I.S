const preview = document.querySelector('#preview');
const botoes = document.querySelectorAll('.switch button');
for (const botao of botoes) {
  botao.addEventListener('click', () => {
    const tema = botao.dataset.id;
    document.documentElement.dataset.tema = tema;
    preview.src = 'interface/' + tema + '.png';
    preview.alt = 'Tela inicial do Jarvis no tema ' + botao.textContent + ', com reator e painel de controle';
    for (const item of botoes) item.setAttribute('aria-pressed', String(item === botao));
  });
}
