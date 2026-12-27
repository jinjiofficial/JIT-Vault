const $ = selector => document.querySelector(selector);
const menu = $('.menu');
const nav = $('nav');
const language = $('.language');
const copy = $('#copy');
const screenImage = $('#screen');
const views = [...document.querySelectorAll('.views button')];
const captions = document.querySelectorAll('figcaption span');
const english = new URLSearchParams(location.search).get('lang') === 'en';

if (english) {
  document.documentElement.lang = 'en';
  document.title = 'JIT VAULT — Local password manager for Windows';
  document.querySelectorAll('[data-en]').forEach(node => node.textContent = node.dataset.en);
  menu.setAttribute('aria-label', 'Menu');
  copy.setAttribute('aria-label', 'Copy command');
  language.hreflang = 'ko';
  language.querySelector('span').textContent = '한국어';
}
language.href = (english ? './' : '?lang=en') + location.hash;
window.addEventListener('hashchange', () => {
  language.href = (english ? './' : '?lang=en') + location.hash;
});

function openMenu(open) {
  menu.setAttribute('aria-expanded', String(open));
  nav.classList.toggle('visible', open);
}
menu.addEventListener('click', () => openMenu(!nav.classList.contains('visible')));
document.addEventListener('click', event => {
  if (!menu.contains(event.target)) openMenu(false);
});
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && nav.classList.contains('visible')) {
    openMenu(false);
    menu.focus();
  }
});

function select(index) {
  views.forEach((button, i) => {
    button.setAttribute('aria-pressed', String(i === index));
    captions[i].hidden = i !== index;
  });
  const view = views[index];
  screenImage.src = view.dataset.image;
  screenImage.alt = 'JIT VAULT · ' + view.textContent;
}
select(english ? 3 : 0);
views.forEach((view, index) => view.addEventListener('click', () => select(index)));

if (navigator.clipboard) {
  copy.hidden = false;
  let timeout;
  copy.addEventListener('click', async () => {
    const command = $('.command code');
    try {
      await navigator.clipboard.writeText(command.textContent);
      copy.classList.add('done');
      clearTimeout(timeout);
      timeout = setTimeout(() => copy.classList.remove('done'), 1800);
    } catch {
      const range = document.createRange();
      range.selectNodeContents(command);
      const selection = window.getSelection();
      selection.removeAllRanges();
      selection.addRange(range);
    }
  });
}
