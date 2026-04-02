/* ============================================
   WARRANCY — Scroll & Intersection Animations
   ============================================ */

(function () {
    // --- Scroll Reveal Observer ---
    const revealElements = document.querySelectorAll('.animate-on-scroll, .step, .bento-card, .pricing-card, .security-card, .faq-item');

    const revealObserver = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('visible');
                // Don't unobserve — allows re-entry if needed
            }
        });
    }, {
        threshold: 0.15,
        rootMargin: '0px 0px -50px 0px'
    });

    revealElements.forEach(el => revealObserver.observe(el));

    // --- Step Line Progress ---
    const stepsContainer = document.querySelector('.steps-container');
    const stepLineProgress = document.getElementById('stepLineProgress');

    if (stepsContainer && stepLineProgress) {
        const stepObserver = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    const rect = stepsContainer.getBoundingClientRect();
                    const containerTop = rect.top;
                    const containerHeight = rect.height;
                    const viewportHeight = window.innerHeight;
                    const progress = Math.min(1, Math.max(0, 
                        (viewportHeight - containerTop) / (containerHeight + viewportHeight * 0.5)
                    ));
                    stepLineProgress.style.height = (progress * 100) + '%';
                }
            });
        }, { threshold: Array.from({ length: 20 }, (_, i) => i / 19) });

        stepObserver.observe(stepsContainer);

        // Also update on scroll for smooth progress
        window.addEventListener('scroll', () => {
            if (stepsContainer) {
                const rect = stepsContainer.getBoundingClientRect();
                const progress = Math.min(1, Math.max(0,
                    (window.innerHeight - rect.top) / (rect.height + window.innerHeight * 0.5)
                ));
                stepLineProgress.style.height = (progress * 100) + '%';
            }
        }, { passive: true });
    }

    // --- Counter Animation ---
    const counters = document.querySelectorAll('.stat-number[data-target]');

    const counterObserver = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting && !entry.target.dataset.counted) {
                entry.target.dataset.counted = 'true';
                animateCounter(entry.target);
            }
        });
    }, { threshold: 0.5 });

    counters.forEach(el => counterObserver.observe(el));

    function animateCounter(el) {
        const target = parseInt(el.dataset.target);
        const suffix = el.dataset.suffix || '';
        const duration = 1500;
        const start = performance.now();

        function update(now) {
            const elapsed = now - start;
            const progress = Math.min(elapsed / duration, 1);
            // Ease out
            const ease = 1 - Math.pow(1 - progress, 3);
            const current = Math.round(ease * target);
            el.textContent = current + suffix;

            if (progress < 1) {
                requestAnimationFrame(update);
            }
        }

        requestAnimationFrame(update);
    }
})();
