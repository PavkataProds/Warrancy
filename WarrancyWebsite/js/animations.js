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
            }
        });
    }, {
        threshold: 0,
        rootMargin: '0px'
    });

    revealElements.forEach(el => revealObserver.observe(el));

    // Immediately reveal elements already in the viewport on page load
    revealElements.forEach(el => {
        const rect = el.getBoundingClientRect();
        if (rect.top < window.innerHeight && rect.bottom > 0) {
            el.classList.add('visible');
        }
    });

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
    }, { threshold: 0, rootMargin: '0px' });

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

    // --- Phone doc card animations triggered on viewport entry ---
    const dualPhones = document.querySelector('.dual-phones');
    if (dualPhones) {
        // If already in view (desktop: phones are in the hero above fold)
        const rect = dualPhones.getBoundingClientRect();
        if (rect.top < window.innerHeight && rect.bottom > 0) {
            dualPhones.classList.add('phones-in-view');
        } else {
            // Mobile: phones are below fold — observe and trigger when scrolled to
            const phonesObserver = new IntersectionObserver((entries) => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        entry.target.classList.add('phones-in-view');
                        phonesObserver.unobserve(entry.target);
                    }
                });
            }, { threshold: 0 });
            phonesObserver.observe(dualPhones);
        }
    }
})();
