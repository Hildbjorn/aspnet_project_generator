// График: сколько времени экономит генератор на каждом шаге запуска.
// Данные демонстрационные — замените на свои.

document.addEventListener('DOMContentLoaded', () => {
  const canvas = document.getElementById('chartjs-speed');
  if (!canvas || typeof Chart === 'undefined') {
    return;
  }

  // Шаг, минуты вручную, минуты с генератором.
  const steps = [
    { label: 'Авторизация', manual: 180, generated: 0.2 },
    { label: 'Шаблоны и стили', manual: 150, generated: 0.2 },
    { label: 'Настройки проекта', manual: 45, generated: 0.2 },
    { label: 'Окружение', manual: 35, generated: 1.5 },
    { label: 'Миграции', manual: 35, generated: 0.5 },
    { label: 'Первый запуск', manual: 25, generated: 0.2 },
    { label: 'Структура проекта', manual: 20, generated: 0.2 },
  ];

  const round = (value) => Math.round(value * 10) / 10;
  const humanize = (minutes) => {
    if (minutes < 1) {
      return 'меньше минуты';
    }
    if (minutes < 60) {
      return `${round(minutes)} мин`;
    }
    const hours = minutes / 60;
    const whole = Math.floor(hours);
    const rest = Math.round((hours - whole) * 60);
    return rest ? `${whole} ч ${rest} мин` : `${whole} ч`;
  };

  const savings = steps.map((step) => round((step.manual - step.generated) / 60));

  new Chart(canvas, {
    type: 'bar',
    data: {
      labels: steps.map((step) => step.label),
      datasets: [
        {
          label: 'Сэкономлено времени',
          data: savings,
          backgroundColor: 'rgba(41, 128, 185, 0.75)',
          hoverBackgroundColor: 'rgba(41, 128, 185, 0.95)',
          borderColor: '#2980b9',
          borderWidth: 1,
          borderRadius: 4,
          borderSkipped: false,
        },
      ],
    },
    options: {
      indexAxis: 'y',
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          display: false,
        },
        tooltip: {
          callbacks: {
            label: (context) => {
              return `Экономия: ${round(context.parsed.x)} ч`;
            },
            afterLabel: (context) => {
              const step = steps[context.dataIndex];
              return [
                `Вручную: ${humanize(step.manual)}`,
                `С генератором: ${humanize(step.generated)}`,
              ];
            },
          },
        },
      },
      scales: {
        x: {
          beginAtZero: true,
          grid: { color: 'rgba(44, 62, 80, 0.08)' },
          ticks: {
            color: '#6b7b8c',
            font: { size: 11 },
            callback: (value) => `${value} ч`,
          },
        },
        y: {
          grid: { display: false },
          ticks: {
            color: '#2c3e50',
            font: { size: 12 },
            autoSkip: false,
          },
        },
      },
    },
  });
});
