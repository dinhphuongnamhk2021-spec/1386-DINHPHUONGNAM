// theme.js – handles dark mode toggle
(() => {
  const themeKey = 'theme';
  const html = document.documentElement;
  const toggleBtn = document.getElementById('themeToggle');

  const applyTheme = (theme) => {
    html.setAttribute('data-theme', theme);
    localStorage.setItem(themeKey, theme);
    if (toggleBtn) {
      toggleBtn.title = theme === 'dark' ? 'Chế độ sáng' : 'Chế độ tối';
    }
  };

  const init = () => {
    const saved = localStorage.getItem(themeKey);
    const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
    const theme = saved || (prefersDark ? 'dark' : 'light');
    applyTheme(theme);
    if (toggleBtn) {
      toggleBtn.addEventListener('click', () => {
        const newTheme = html.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
        applyTheme(newTheme);
      });
    }
  };

  init();
})();
