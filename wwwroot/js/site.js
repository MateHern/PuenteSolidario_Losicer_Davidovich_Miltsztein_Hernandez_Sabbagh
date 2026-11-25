// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

document.addEventListener('DOMContentLoaded', () => {
  const toggleButton = document.querySelector('[data-nav-toggle]');
  const mobileNav = document.querySelector('[data-mobile-nav]');
  const yearTarget = document.querySelector('[data-current-year]');

  if (yearTarget) {
    yearTarget.textContent = new Date().getFullYear();
  }

  if (toggleButton && mobileNav) {
    toggleButton.addEventListener('click', () => {
      const isExpanded = toggleButton.getAttribute('aria-expanded') === 'true';
      toggleButton.setAttribute('aria-expanded', String(!isExpanded));
      mobileNav.classList.toggle('hidden');
    });
  }

  const commentRatings = document.querySelectorAll('.comment-rating');

  commentRatings.forEach((rating) => {
    const hiddenRating = rating.querySelector('input[name="calificacion"]');
    const stars = Array.from(rating.querySelectorAll('.comment-star'));

    const pintarEstrellas = (cantidad) => {
      stars.forEach((star) => {
        const valor = Number(star.dataset.rating);
        star.classList.toggle('is-active', valor <= cantidad);
        star.setAttribute('aria-checked', valor === cantidad ? 'true' : 'false');
      });

      if (hiddenRating) {
        hiddenRating.value = String(cantidad);
      }
    };

    stars.forEach((star) => {
      star.addEventListener('click', () => {
        pintarEstrellas(Number(star.dataset.rating));
      });
    });

    pintarEstrellas(hiddenRating ? Number(hiddenRating.value) : 5);
  });
});
