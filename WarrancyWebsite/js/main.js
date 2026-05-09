/* ============================================
   WARRANCY — Main Application Logic
   Navigation, carousel, FAQ, billing toggle
   ============================================ */

// Backend API base URL — update this to match your deployed backend
const WARRANCY_API = 'https://warrancy-backend.azurewebsites.net';

// Client-side cooldown to mirror the server-side 10-minute limit
const CONTACT_COOLDOWN_MS = 10 * 60 * 1000;

(function () {
    // --- Navbar Scroll Effect ---
    const navbar = document.getElementById('navbar');

    window.addEventListener('scroll', () => {
        if (window.scrollY > 50) {
            navbar.classList.add('scrolled');
        } else {
            navbar.classList.remove('scrolled');
        }
    }, { passive: true });

    // --- Mobile Menu Toggle ---
    const mobileToggle = document.getElementById('mobileToggle');
    const navLinks = document.getElementById('navLinks');

    if (mobileToggle && navLinks) {
        mobileToggle.addEventListener('click', () => {
            mobileToggle.classList.toggle('active');
            navLinks.classList.toggle('active');
            document.body.style.overflow = navLinks.classList.contains('active') ? 'hidden' : '';
        });

        // Close menu on link click
        navLinks.querySelectorAll('a').forEach(link => {
            link.addEventListener('click', () => {
                mobileToggle.classList.remove('active');
                navLinks.classList.remove('active');
                document.body.style.overflow = '';
            });
        });
    }

    // --- Smooth Scroll for Anchor Links ---
    document.querySelectorAll('a[href^="#"]').forEach(anchor => {
        anchor.addEventListener('click', function (e) {
            const targetId = this.getAttribute('href');
            if (targetId === '#') return;
            const target = document.querySelector(targetId);
            if (target) {
                e.preventDefault();
                const offset = 80; // navbar height
                const top = target.getBoundingClientRect().top + window.pageYOffset - offset;
                window.scrollTo({ top, behavior: 'smooth' });
            }
        });
    });

    // --- FAQ Accordion ---
    const faqItems = document.querySelectorAll('.faq-item');

    faqItems.forEach(item => {
        const question = item.querySelector('.faq-question');
        const answer = item.querySelector('.faq-answer');

        question.addEventListener('click', () => {
            const isActive = item.classList.contains('active');

            // Close all
            faqItems.forEach(fi => {
                fi.classList.remove('active');
                fi.querySelector('.faq-answer').style.maxHeight = '0';
            });

            // Open clicked (if it was closed)
            if (!isActive) {
                item.classList.add('active');
                answer.style.maxHeight = answer.scrollHeight + 'px';
            }
        });
    });

    // --- Billing Toggle ---
    const billingToggle = document.getElementById('billingToggle');
    const monthlyLabel = document.querySelector('[data-period="monthly"]');
    const yearlyLabel = document.querySelector('[data-period="yearly"]');
    let isYearly = false;

    if (billingToggle) {
        // Set initial state
        monthlyLabel.classList.add('active');

        billingToggle.addEventListener('click', () => {
            isYearly = !isYearly;
            billingToggle.classList.toggle('active', isYearly);

            monthlyLabel.classList.toggle('active', !isYearly);
            yearlyLabel.classList.toggle('active', isYearly);

            // Update prices
            document.querySelectorAll('.price-amount[data-monthly]').forEach(el => {
                el.textContent = isYearly ? el.dataset.yearly : el.dataset.monthly;
            });
            document.querySelectorAll('.price-period[data-monthly]').forEach(el => {
                el.textContent = isYearly ? el.dataset.yearly : el.dataset.monthly;
            });
        });
    }

    // --- Document Showcase Carousel ---
    const carouselTrack = document.querySelector('.carousel-track');
    const prevBtn = document.querySelector('.carousel-btn.prev');
    const nextBtn = document.querySelector('.carousel-btn.next');
    const dotsContainer = document.getElementById('carouselDots');

    if (carouselTrack && prevBtn && nextBtn && dotsContainer) {
        const cards = carouselTrack.querySelectorAll('.showcase-card');
        let currentIndex = 0;
        let cardWidth = 324; // min-width + gap

        // Create dots
        cards.forEach((_, i) => {
            const dot = document.createElement('div');
            dot.classList.add('dot');
            if (i === 0) dot.classList.add('active');
            dot.addEventListener('click', () => goTo(i));
            dotsContainer.appendChild(dot);
        });

        function updateCardWidth() {
            const card = cards[0];
            if (card) {
                const style = getComputedStyle(card);
                cardWidth = card.offsetWidth + parseInt(style.marginRight || 0) + 24; // gap
            }
        }

        function goTo(index) {
            const maxIndex = Math.max(0, cards.length - getVisibleCount());
            currentIndex = Math.max(0, Math.min(index, maxIndex));
            updateCardWidth();
            carouselTrack.style.transform = `translateX(-${currentIndex * cardWidth}px)`;

            // Update dots
            dotsContainer.querySelectorAll('.dot').forEach((d, i) => {
                d.classList.toggle('active', i === currentIndex);
            });
        }

        function getVisibleCount() {
            const containerWidth = carouselTrack.parentElement.offsetWidth;
            return Math.floor(containerWidth / cardWidth) || 1;
        }

        prevBtn.addEventListener('click', () => goTo(currentIndex - 1));
        nextBtn.addEventListener('click', () => goTo(currentIndex + 1));

        // Touch/swipe support
        let startX = 0;
        let isDragging = false;

        carouselTrack.addEventListener('touchstart', (e) => {
            startX = e.touches[0].clientX;
            isDragging = true;
        }, { passive: true });

        carouselTrack.addEventListener('touchend', (e) => {
            if (!isDragging) return;
            const endX = e.changedTouches[0].clientX;
            const diff = startX - endX;

            if (Math.abs(diff) > 50) {
                if (diff > 0) goTo(currentIndex + 1);
                else goTo(currentIndex - 1);
            }
            isDragging = false;
        }, { passive: true });

        window.addEventListener('resize', () => {
            updateCardWidth();
            goTo(currentIndex);
        });

        updateCardWidth();
    }

    // --- Button Hover Ripple Effect ---
    document.querySelectorAll('.btn-primary').forEach(btn => {
        btn.addEventListener('mousemove', (e) => {
            const rect = btn.getBoundingClientRect();
            const x = ((e.clientX - rect.left) / rect.width) * 100;
            const y = ((e.clientY - rect.top) / rect.height) * 100;
            btn.style.setProperty('--x', x + '%');
            btn.style.setProperty('--y', y + '%');
        });
    });

    // --- Active Nav Link Highlighting ---
    const sections = document.querySelectorAll('section[id]');
    const navAnchors = document.querySelectorAll('.nav-links a');

    window.addEventListener('scroll', () => {
        const scrollY = window.pageYOffset;

        sections.forEach(section => {
            const top = section.offsetTop - 120;
            const height = section.offsetHeight;
            const id = section.getAttribute('id');

            if (scrollY >= top && scrollY < top + height) {
                navAnchors.forEach(a => {
                    a.classList.remove('active');
                    if (a.getAttribute('href') === '#' + id) {
                        a.classList.add('active');
                    }
                });
            }
        });
    }, { passive: true });

    // --- Architecture Diagram Interactive Hover ---
    const archNodes = document.querySelectorAll('.arch-node');
    archNodes.forEach(node => {
        node.addEventListener('mouseenter', () => {
            node.style.zIndex = '10';
        });
        node.addEventListener('mouseleave', () => {
            node.style.zIndex = '2';
        });
    });

    // --- Contact Form ---
    const supportForm = document.getElementById('supportForm');
    const messageInput = document.getElementById('supportMessage');
    const charCount = document.getElementById('charCount');
    const fileInput = document.getElementById('supportScreenshot');
    const preview = document.getElementById('screenshotPreview');
    const previewImg = document.getElementById('screenshotImg');
    const removeBtn = document.getElementById('removeScreenshot');
    const attachLabel = document.querySelector('.attach-label');

    if (messageInput && charCount) {
        messageInput.addEventListener('input', () => {
            charCount.textContent = messageInput.value.length;
        });
    }

    if (attachLabel && fileInput) {
        attachLabel.addEventListener('click', () => fileInput.click());

        fileInput.addEventListener('change', () => {
            const file = fileInput.files[0];
            if (file && file.type.startsWith('image/')) {
                const reader = new FileReader();
                reader.onload = (e) => {
                    previewImg.src = e.target.result;
                    preview.style.display = 'block';
                };
                reader.readAsDataURL(file);
            }
        });
    }

    if (removeBtn) {
        removeBtn.addEventListener('click', () => {
            fileInput.value = '';
            preview.style.display = 'none';
            previewImg.src = '';
        });
    }

    const SUBMIT_ICON = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="22" y1="2" x2="11" y2="13"/><polygon points="22 2 15 22 11 13 2 9 22 2"/></svg>';
    const SENT_ICON   = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="20 6 9 17 4 12"/></svg>';

    // Find or create an error message element below the form
    function getOrCreateFormError() {
        let el = document.getElementById('contactFormError');
        if (!el) {
            el = document.createElement('p');
            el.id = 'contactFormError';
            el.style.cssText = 'color:#f87171;font-size:.875rem;margin-top:.5rem;display:none;';
            supportForm.appendChild(el);
        }
        return el;
    }

    function showFormError(msg) {
        const el = getOrCreateFormError();
        el.textContent = msg;
        el.style.display = 'block';
    }

    function hideFormError() {
        const el = document.getElementById('contactFormError');
        if (el) el.style.display = 'none';
    }

    if (supportForm) {
        supportForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            hideFormError();

            const btn = supportForm.querySelector('.submit-btn');
            const name     = document.getElementById('supportName').value.trim();
            const email    = document.getElementById('supportEmail').value.trim();
            const category = document.getElementById('supportType').value;
            const message  = messageInput.value.trim();
            const screenshot = fileInput ? fileInput.files[0] : null;

            // --- Client-side cooldown check (mirrors server-side 10 min) ---
            const lastSent = parseInt(localStorage.getItem('warrancyContactLastSent') || '0', 10);
            const remaining = CONTACT_COOLDOWN_MS - (Date.now() - lastSent);
            if (remaining > 0) {
                const mins = Math.ceil(remaining / 60000);
                showFormError(`Please wait ${mins} more minute${mins !== 1 ? 's' : ''} before sending another message.`);
                return;
            }

            // --- Disable button and show loading state ---
            btn.disabled = true;
            btn.innerHTML = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10" stroke-dasharray="31.4" stroke-dashoffset="10"><animateTransform attributeName="transform" type="rotate" from="0 12 12" to="360 12 12" dur="0.8s" repeatCount="indefinite"/></circle></svg> Sending…';

            try {
                const formData = new FormData();
                formData.append('name', name);
                formData.append('email', email);
                formData.append('category', category);
                formData.append('message', message);
                if (screenshot) formData.append('screenshot', screenshot);

                const response = await fetch(`${WARRANCY_API}/api/contact`, {
                    method: 'POST',
                    body: formData
                });

                if (response.ok) {
                    localStorage.setItem('warrancyContactLastSent', Date.now().toString());
                    btn.innerHTML = `${SENT_ICON} Sent!`;
                    btn.style.background = 'linear-gradient(135deg, #059669, #34d399)';
                    setTimeout(() => {
                        btn.innerHTML = `${SUBMIT_ICON} Submit Ticket`;
                        btn.style.background = '';
                        btn.disabled = false;
                        supportForm.reset();
                        if (charCount) charCount.textContent = '0';
                        if (preview) preview.style.display = 'none';
                    }, 2500);
                } else if (response.status === 429) {
                    const data = await response.json().catch(() => ({}));
                    const mins = Math.ceil((data.remainingSeconds || 600) / 60);
                    showFormError(`Please wait ${mins} more minute${mins !== 1 ? 's' : ''} before sending another message.`);
                    btn.innerHTML = `${SUBMIT_ICON} Submit Ticket`;
                    btn.disabled = false;
                } else {
                    const text = await response.text().catch(() => '');
                    showFormError(text || 'Submission failed. Please try again.');
                    btn.innerHTML = `${SUBMIT_ICON} Submit Ticket`;
                    btn.disabled = false;
                }
            } catch (_err) {
                showFormError('Could not reach the server. Please check your connection and try again.');
                btn.innerHTML = `${SUBMIT_ICON} Submit Ticket`;
                btn.disabled = false;
            }
        });
    }

})();
