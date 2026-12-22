// Универсальные скрипты интерфейса

const ALERT_DISPLAY_DELAY = 6000;
let alertHideTimeout = null;

document.addEventListener('DOMContentLoaded', () => {
  const navbarMini = document.getElementById('navbar_mini');
  const headerPlug = document.getElementById('header_plug_mini');
  const scrollToTop = document.getElementById('scrollToTop');

  const updateMiniNavbar = () => {
    if (!navbarMini) return;
    const visible = window.scrollY > 80;
    navbarMini.style.display = visible ? '' : 'none';
    if (headerPlug) {
      headerPlug.style.display = visible ? 'block' : 'none';
    }
  };

  const updateScrollButton = () => {
    if (!scrollToTop) return;
    scrollToTop.style.display = window.scrollY > 300 ? 'block' : 'none';
  };

  window.addEventListener('scroll', () => {
    updateMiniNavbar();
    updateScrollButton();
  });

  updateMiniNavbar();
  updateScrollButton();

  if (scrollToTop) {
    scrollToTop.addEventListener('click', (event) => {
      event.preventDefault();
      window.scrollTo({ top: 0, behavior: 'smooth' });
    });
  }

  document.querySelectorAll('.alert').forEach((alert) => {
    if (alert.closest('#messages')) {
      return;
    }
    window.setTimeout(() => {
      if (typeof bootstrap !== 'undefined' && bootstrap.Alert) {
        bootstrap.Alert.getOrCreateInstance(alert).close();
      }
    }, 4000);
  });

  if (typeof bootstrap !== 'undefined' && bootstrap.Tooltip) {
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach((element) => {
      bootstrap.Tooltip.getOrCreateInstance(element);
    });
  }

  setupAvatarPreview();
  showAlertMessages();

  document.body.addEventListener('htmx:afterSwap', () => {
    showAlertMessages();
  });
});

function showAlertMessages(delay = ALERT_DISPLAY_DELAY) {
  const container = document.querySelector('.alert_messages');
  const messages = document.getElementById('messages');
  if (!container || !messages) {
    return;
  }

  container.classList.add('show');
  window.clearTimeout(alertHideTimeout);

  alertHideTimeout = window.setTimeout(() => {
    container.classList.remove('show');
    window.setTimeout(() => {
      messages.innerHTML = '';
    }, 500);
  }, delay);
}

function setupAvatarPreview() {
  document.addEventListener('change', (event) => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || input.id !== 'image_field') {
      return;
    }

    const container = input.closest('#image_preview');
    const image = container ? container.querySelector('img') : null;
    if (!image) {
      return;
    }

    if (!image.dataset.originalSrc) {
      image.dataset.originalSrc = image.getAttribute('src') || '';
    }

    const file = input.files && input.files[0];
    if (!file) {
      image.src = image.dataset.originalSrc;
      return;
    }

    if (!file.type.startsWith('image/')) {
      return;
    }

    if (image.dataset.objectUrl) {
      URL.revokeObjectURL(image.dataset.objectUrl);
    }

    const objectUrl = URL.createObjectURL(file);
    image.dataset.objectUrl = objectUrl;
    image.src = objectUrl;
  });
}
