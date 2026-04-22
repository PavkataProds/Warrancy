/* ============================================================
   WARRANCY — Translations (EN / BG)
   All user-visible strings for the main page.
   ============================================================ */

const translations = {
    en: {
        /* --- Nav --- */
        'nav-features': 'Features',
        'nav-works': 'How It Works',
        'nav-pricing': 'Pricing',
        'nav-security': 'Security',
        'nav-faq': 'FAQ',
        'nav-contact': 'Contact',
        'nav-cta': 'Get Started',

        /* --- Hero --- */
        'hero-badge': 'AI-Powered Document Management',
        'hero-title-1': 'Protect What',
        'hero-title-2': 'Matters Most',
        'hero-subtitle': 'Warrancy uses artificial intelligence to scan, classify, and track your warranties, contracts, invoices, and certificates — so you never miss an expiration again.',
        'hero-cta-primary': 'Start Free',
        'hero-cta-secondary': 'See How It Works',
        'stat-label-1': 'Document Types',
        'stat-label-2': 'OCR Accuracy',
        'stat-label-3': 'Avg. Scan Time',

        /* --- CTA section --- */
        'cta-title': 'Ready to <span class="gradient-text">Protect What Matters?</span>',
        'cta-desc': 'Join thousands of users who never miss an expiration date. Start free — no credit card required.',
        'cta-ios': 'Download for iOS',
        'cta-android': 'Get on Android',

        /* --- Trust bar --- */
        'trust-text': 'Trusted document management for',
        'trust-homeowners': 'Homeowners',
        'trust-businesses': 'Businesses',
        'trust-families': 'Families',
        'trust-freelancers': 'Freelancers',
        'trust-enterprise': 'Enterprise Teams',

        /* --- Features section --- */
        'feat-tag': 'Features',
        'feat-title': 'Everything You Need to <span class="gradient-text">Stay Protected</span>',
        'feat-subtitle': 'From AI-powered scanning to real-time expiration tracking, Warrancy gives you complete control over your important documents.',
        'feat-scan-title': 'AI Document Scanning',
        'feat-scan-desc': 'Point your camera at any document. Our AI instantly classifies the type and extracts all key fields — product names, dates, amounts, serial numbers — in seconds.',
        'feat-track-title': 'Expiration Tracking',
        'feat-track-desc': 'Real-time monitoring with smart status indicators. Get notified 30, 14, or 1 day before any document expires.',
        'feat-types-title': '6 Document Types',
        'feat-types-desc': 'Warranties, contracts, invoices, certificates, templates, and file storage — all in one place.',
        'feat-notify-title': 'Smart Notifications',
        'feat-notify-desc': 'Push alerts for expirations, renewals, and important dates. Customize reminders per document.',
        'feat-tmpl-title': 'Custom Templates',
        'feat-tmpl-desc': 'Design your own document types with custom fields. Create templates once, reuse them forever — perfect for recurring documents.',
        'feat-files-title': 'Store Any File',
        'feat-files-desc': 'Receipts, civil insurance, car inspection, vignette, registration — anything worth keeping. Snap a photo, upload in seconds, and find it instantly when you need it.',
        'files-receipts-label': 'Receipts',
        'files-car-label': 'Car Documents',
        'fwp-receipts': 'Receipts',
        'fwp-civil': 'Civil Insurance',
        'fwp-inspection': 'Car Inspection',
        'fwp-vignette': 'Vignette',
        'fwp-reg': 'Registration',
        'fwp-more': '+ anything else',
        /* car document item names */
        'car-name-civil': 'Civil Insurance',
        'car-name-inspection': 'Car Inspection',
        'car-name-vignette': 'Vignette Sticker',
        'car-name-reg': 'Registration',
        /* scan demo labels */
        'sr-label-type': 'Type:',
        'sr-label-product': 'Product:',
        'sr-label-expires': 'Expires:',
        'sr-label-store': 'Store:',
        'sr-label-serial': 'Serial:',
        'sr-label-status': 'Status:',
        'sr-val-type': 'Warranty',
        'sr-val-active': 'Active',
        'sr-conf-label': 'AI Confidence',
        /* status demo */
        'sb-active': 'Active',
        'sb-expiring': 'Expiring',
        'sb-expired': 'Expired',
        /* doc type chips */
        'dt-warranty': 'Warranty',
        'dt-contract': 'Contract',
        'dt-invoice': 'Invoice',
        'dt-cert': 'Certificate',
        'dt-file': 'File',
        'dt-tmpl': 'Template',
        /* notify demo */
        'nb-1-title': 'Warranty expiring in 14 days',
        'nb-1-sub': 'Samsung TV — expires Apr 16',
        'nb-2-title': 'Contract renewal due',
        'nb-2-sub': 'Office lease — renew by May 1',
        'nb-3-title': 'AI scan completed',
        'nb-3-sub': 'Invoice #4821 — 6 fields extracted',
        'nb-4-title': 'Certificate expired!',
        'nb-4-sub': 'SSL Cert — expired yesterday',
        'ns-row-30': '30 days before',
        'ns-row-14': '14 days before',
        'ns-row-1': '1 day before',

        /* --- How It Works --- */
        'hiw-tag': 'How It Works',
        'hiw-title': 'Three Steps to <span class="gradient-text">Total Protection</span>',
        'hiw-subtitle': 'Getting started with Warrancy takes less than a minute.',
        'step1-title': 'Scan or Upload',
        'step1-desc': 'Take a photo of any document or upload a PDF. Our AI automatically detects the document type and extracts key information like dates, amounts, and names.',
        'step2-title': 'Organize Automatically',
        'step2-desc': 'Documents are auto-classified into categories — warranties, contracts, invoices, certificates. Edit details, add attachments, and keep everything in order.',
        'step3-title': 'Never Miss a Date',
        'step3-desc': "Warrancy monitors all expiration dates and sends you push notifications at customizable intervals — 30 days, 14 days, and 1 day before expiry. You'll never miss an important date again.",
        /* step illustrations */
        'si-field-1': 'Type detected',
        'si-field-2': 'Dates extracted',
        'si-field-3': 'Amount found',
        'org-warranties': 'Warranties',
        'org-contracts': 'Contracts',
        'org-invoices': 'Invoices',
        'org-certs': 'Certificates',
        'org-files': 'Files',
        'si-tl-30': '30 days — Friendly reminder',
        'si-tl-14': '14 days — Action needed',
        'si-tl-1': '1 day — Urgent alert',

        /* --- Architecture --- */
        'arch-tag': 'Architecture',
        'arch-title': 'Built for <span class="gradient-text">Speed & Security</span>',
        'arch-subtitle': "See how Warrancy's intelligent infrastructure keeps your documents safe and accessible.",
        'arch-you': 'You',
        'arch-app': 'Warrancy App',
        'arch-api': 'Secure API',
        'arch-ai': 'AI Engine',
        'arch-db': 'Encrypted Storage',
        'arch-notify': 'Notifications',

        /* --- Pricing --- */
        'price-tag': 'Pricing',
        'price-title': 'Choose Your <span class="gradient-text">Protection Level</span>',
        'price-subtitle': 'Start free, upgrade when you need more power.',
        'toggle-monthly': 'Monthly',
        'toggle-yearly': 'Yearly',
        'save-badge': 'Save 18%',
        'price-period-monthly': '/month',
        'price-period-yearly': '/year',
        /* Free tier */
        'tier-free-name': 'Free',
        'tier-free-period': '/forever',
        'tier-free-desc': 'Perfect for getting started',
        'feat-docs-5': '5 Documents',
        'feat-storage-15': '15 MB Storage',
        'feat-scans-3': '3 AI Scans',
        'feat-push': 'Push Notifications',
        'feat-support-std': 'Standard Support',
        'feat-no-templates': 'Custom Templates',
        'feat-no-adfree': 'Ad-Free Experience',
        'btn-get-free': 'Get Started Free',
        /* Premium tier */
        'tier-premium-ribbon': 'Most Popular',
        'tier-premium-name': 'Premium',
        'tier-premium-desc': 'For power users who need it all',
        'feat-docs-unl': '<strong>Unlimited</strong> Documents',
        'feat-storage-5gb': '<strong>5 GB</strong> Storage',
        'feat-scans-unl': '<strong>Unlimited</strong> AI Scans',
        'feat-templates': 'Custom Templates',
        'feat-tmpl-lib': 'Full Template Library',
        'feat-adfree': 'Ad-Free Experience',
        'feat-support-pri': 'Priority Support',
        'btn-upgrade': 'Upgrade to Premium',
        /* Enterprise tier */
        'tier-enterprise-name': 'Enterprise',
        'tier-enterprise-price': 'Coming Soon',
        'tier-enterprise-desc': 'For teams and organizations',
        'feat-everything-unl': '<strong>Unlimited</strong> Everything',
        'feat-storage-unl': '<strong>Unlimited</strong> Storage',
        'feat-team': 'Team Management',
        'feat-support-ded': 'Dedicated Support',
        'feat-sla': 'SLA Guarantee',
        'btn-contact-sales': 'Contact Sales',

        /* --- Security --- */
        'sec-tag': 'Security',
        'sec-title': 'Enterprise-Grade <span class="gradient-text">Security</span>',
        'sec-subtitle': 'Your documents deserve bank-level protection. We deliver it.',
        'sec-1-title': 'End-to-End Encryption',
        'sec-1-desc': 'All data is encrypted in transit (TLS 1.3) and at rest (AES-256). Your documents are unreadable to anyone but you.',
        'sec-2-title': 'Microsoft Entra ID',
        'sec-2-desc': 'Enterprise-grade authentication powered by Azure Active Directory B2C. Multi-factor authentication included.',
        'sec-3-title': 'Azure Cloud Infrastructure',
        'sec-3-desc': 'Hosted on Microsoft Azure with automatic backups, geo-redundancy, and 99.9% uptime SLA.',
        'sec-4-title': 'GDPR Compliant',
        'sec-4-desc': 'Full compliance with European data protection regulations. Your data, your rights, always.',

        /* --- FAQ --- */
        'faq-tag': 'FAQ',
        'faq-title': 'Frequently Asked <span class="gradient-text">Questions</span>',
        'faq-1-q': 'What document types can Warrancy manage?',
        'faq-1-a': 'Warrancy supports six document types: Warranties, Contracts, Invoices, Certificates, Templates, and File storage. Each type has specialized fields and tracking capabilities.',
        'faq-2-q': 'How does AI scanning work?',
        'faq-2-a': 'Simply take a photo of your document or upload a PDF. Our AI engine uses advanced OCR technology to classify the document type and automatically extract key fields like product names, dates, amounts, serial numbers, and more — all in about 3 seconds.',
        'faq-3-q': 'Is my data secure?',
        'faq-3-a': "Absolutely. We use enterprise-grade security with Microsoft Entra ID (Azure AD B2C) for authentication, TLS 1.3 encryption in transit, AES-256 encryption at rest, and host everything on Microsoft Azure with geo-redundant backups. We're also fully GDPR compliant.",
        'faq-4-q': 'Can I use Warrancy on multiple devices?',
        'faq-4-a': 'Yes! Warrancy works on iOS, Android, Windows, and macOS. Your documents sync across all devices in real-time via our cloud infrastructure.',
        'faq-5-q': 'What happens when a document is about to expire?',
        'faq-5-a': "Warrancy monitors all your document expiration dates and sends push notifications at customizable intervals — 30 days, 14 days, and 1 day before expiry. You'll never miss an important date again.",
        'faq-6-q': 'Can I cancel my Premium subscription?',
        'faq-6-a': "Yes, you can cancel anytime through the App Store or Google Play. You'll continue to have Premium access until the end of your current billing period. Your documents remain safe and accessible even after downgrading.",
        'faq-7-q': 'What languages are supported?',
        'faq-7-a': 'Warrancy currently supports English and Bulgarian, with more languages coming soon. The AI scanner can process documents in multiple languages.',

        /* --- Contact --- */
        'contact-tag': 'Contact',
        'contact-title': 'Get in <span class="gradient-text">Touch</span>',
        'contact-subtitle': "Have a question, found a bug, or want to request a feature? We'd love to hear from you.",
        'form-name-label': 'Your Name',
        'form-name-ph': 'John Doe',
        'form-email-label': 'Email Address',
        'form-email-ph': 'john@example.com',
        'form-cat-label': 'Category',
        'opt-bug': 'Bug Report',
        'opt-feature': 'Feature Request',
        'opt-feedback': 'General Feedback',
        'opt-billing': 'Billing Question',
        'opt-other': 'Other',
        'form-msg-label': 'Message',
        'form-msg-ph': 'Describe your issue, idea, or feedback...',
        'form-attach': 'Attach Screenshot (optional)',
        'btn-submit': 'Submit Ticket',
        'ci-email-lbl': 'Email',
        'ci-location-lbl': 'Location',
        'ci-response-lbl': 'Response Time',
        'ci-response-val': 'Within 24 hours',
        'ci-why-title': 'Why Contact Us?',
        'ci-reason-1': 'Report bugs or issues',
        'ci-reason-2': 'Request new features',
        'ci-reason-3': 'Billing & subscription help',
        'ci-reason-4': 'General feedback & ideas',
        'promo-title': 'Download Warrancy',
        'promo-sub': 'Available on iOS & Android',
        'promo-btn': 'Get the App',

        /* --- Footer --- */
        'footer-brand-desc': 'AI-powered document management that protects what matters most.',
        'footer-location': 'Sofia, Bulgaria',
        'footer-product': 'Product',
        'footer-company': 'Company',
        'footer-legal': 'Legal',
        'footer-about': 'About',
        'footer-privacy': 'Privacy Policy',
        'footer-terms': 'Terms of Service',
        'footer-gdpr': 'GDPR',
        'footer-copyright': '© 2026 Warrancy. All rights reserved.',
    },

    bg: {
        /* --- Nav --- */
        'nav-features': 'Функции',
        'nav-works': 'Как работи',
        'nav-pricing': 'Цени',
        'nav-security': 'Сигурност',
        'nav-faq': 'ЧЗВ',
        'nav-contact': 'Контакти',
        'nav-cta': 'Започнете',

        /* --- Hero --- */
        'hero-badge': 'Управление на документи с ИИ',
        'hero-title-1': 'Защитете',
        'hero-title-2': 'Най-важното',
        'hero-subtitle': 'Warrancy използва изкуствен интелект за сканиране, класифициране и проследяване на вашите гаранции, договори, фактури и сертификати — за да не пропускате срокове.',
        'hero-cta-primary': 'Започнете безплатно',
        'hero-cta-secondary': 'Вижте как работи',
        'stat-label-1': 'Вида документи',
        'stat-label-2': 'Точност на OCR',
        'stat-label-3': 'Средно за сканиране',

        /* --- CTA section --- */
        'cta-title': 'Готови ли сте да <span class="gradient-text">Защитите Важното?</span>',
        'cta-desc': 'Присъединете се към хиляди потребители, които никога не пропускат срок. Започнете безплатно — без кредитна карта.',
        'cta-ios': 'Изтеглете за iOS',
        'cta-android': 'Вземете за Android',

        /* --- Trust bar --- */
        'trust-text': 'Доверено управление на документи за',
        'trust-homeowners': 'Домакинства',
        'trust-businesses': 'Бизнеси',
        'trust-families': 'Семейства',
        'trust-freelancers': 'Фрийлансъри',
        'trust-enterprise': 'Корпоративни екипи',

        /* --- Features section --- */
        'feat-tag': 'Функции',
        'feat-title': 'Всичко необходимо за <span class="gradient-text">Защита</span>',
        'feat-subtitle': 'От ИИ-сканиране до проследяване на срокове в реално време — Warrancy ви дава пълен контрол над важните ви документи.',
        'feat-scan-title': 'Сканиране с ИИ',
        'feat-scan-desc': 'Насочете камерата към документа. ИИ класифицира типа и извлича ключовите полета — имена, дати, суми, серийни номера — за секунди.',
        'feat-track-title': 'Проследяване на срокове',
        'feat-track-desc': 'Мониторинг в реално време с умни индикатори. Получавайте известия 30, 14 или 1 ден преди изтичане на документ.',
        'feat-types-title': '6 вида документи',
        'feat-types-desc': 'Гаранции, договори, фактури, сертификати, шаблони и файлове — всичко на едно място.',
        'feat-notify-title': 'Умни известия',
        'feat-notify-desc': 'Push известия за срокове, подновявания и важни дати. Персонализирани напомняния за всеки документ.',
        'feat-tmpl-title': 'Персонализирани шаблони',
        'feat-tmpl-desc': 'Проектирайте собствени типове документи с персонализирани полета. Създайте шаблон веднъж, ползвайте го многократно.',
        'feat-files-title': 'Съхранявай всякакви файлове',
        'feat-files-desc': 'Касови бележки, гражданска застраховка, технически преглед, винетка, СУМПС — всичко, което може да ви потрябва. Снимайте и намирайте за секунди.',
        'files-receipts-label': 'Касови бележки',
        'files-car-label': 'Документи за кола',
        'fwp-receipts': 'Касови бележки',
        'fwp-civil': 'Гражданска застраховка',
        'fwp-inspection': 'Технически преглед',
        'fwp-vignette': 'Винетка',
        'fwp-reg': 'СУМПС',
        'fwp-more': '+ каквото и да е друго',
        /* car document item names */
        'car-name-civil': 'Гражданска отговорност',
        'car-name-inspection': 'Технически преглед',
        'car-name-vignette': 'Стикер Винетка',
        'car-name-reg': 'СУМПС',
        /* scan demo labels */
        'sr-label-type': 'Тип:',
        'sr-label-product': 'Продукт:',
        'sr-label-expires': 'Изтича:',
        'sr-label-store': 'Магазин:',
        'sr-label-serial': 'Сер. №:',
        'sr-label-status': 'Статус:',
        'sr-val-type': 'Гаранция',
        'sr-val-active': 'Активен',
        'sr-conf-label': 'Доверие на ИИ',
        /* status demo */
        'sb-active': 'Активен',
        'sb-expiring': 'Изтичащ',
        'sb-expired': 'Изтекъл',
        /* doc type chips */
        'dt-warranty': 'Гаранция',
        'dt-contract': 'Договор',
        'dt-invoice': 'Фактура',
        'dt-cert': 'Сертификат',
        'dt-file': 'Файл',
        'dt-tmpl': 'Шаблон',
        /* notify demo */
        'nb-1-title': 'Гаранция изтича след 14 дни',
        'nb-1-sub': 'Samsung TV — изтича на 16 апр',
        'nb-2-title': 'Предстои подновяване на договор',
        'nb-2-sub': 'Офис наем — поднови до 1 май',
        'nb-3-title': 'ИИ сканирането завърши',
        'nb-3-sub': 'Фактура #4821 — извлечени 6 полета',
        'nb-4-title': 'Сертификатът изтече!',
        'nb-4-sub': 'SSL сертификат — изтекъл вчера',
        'ns-row-30': '30 дни преди',
        'ns-row-14': '14 дни преди',
        'ns-row-1': '1 ден преди',

        /* --- How It Works --- */
        'hiw-tag': 'Как работи',
        'hiw-title': 'Три стъпки към <span class="gradient-text">Пълна защита</span>',
        'hiw-subtitle': 'Започването с Warrancy отнема по-малко от минута.',
        'step1-title': 'Сканирайте или качете',
        'step1-desc': 'Снимайте документ или качете PDF. ИИ автоматично разпознава типа и извлича ключова информация — дати, суми, имена.',
        'step2-title': 'Организирайте автоматично',
        'step2-desc': 'Документите се класифицират автоматично — гаранции, договори, фактури, сертификати. Редактирайте детайли, добавяйте прикачени файлове и поддържайте ред.',
        'step3-title': 'Никога не пропускайте дата',
        'step3-desc': 'Warrancy следи всички срокове и изпраща push известия — 30 дни, 14 дни и 1 ден преди изтичане. Никога повече пропуснати срокове.',
        /* step illustrations */
        'si-field-1': 'Тип разпознат',
        'si-field-2': 'Дати извлечени',
        'si-field-3': 'Сума намерена',
        'org-warranties': 'Гаранции',
        'org-contracts': 'Договори',
        'org-invoices': 'Фактури',
        'org-certs': 'Сертификати',
        'org-files': 'Файлове',
        'si-tl-30': '30 дни — Приятелско напомняне',
        'si-tl-14': '14 дни — Нужно е действие',
        'si-tl-1': '1 ден — Спешно известие',

        /* --- Architecture --- */
        'arch-tag': 'Архитектура',
        'arch-title': 'Създаден за <span class="gradient-text">Скорост и сигурност</span>',
        'arch-subtitle': 'Вижте как интелигентната инфраструктура на Warrancy пази вашите документи сигурни и достъпни.',
        'arch-you': 'Вие',
        'arch-app': 'Warrancy',
        'arch-api': 'Защитен API',
        'arch-ai': 'ИИ машина',
        'arch-db': 'Криптирано хранилище',
        'arch-notify': 'Известия',

        /* --- Pricing --- */
        'price-tag': 'Цени',
        'price-title': 'Изберете своето <span class="gradient-text">Ниво на защита</span>',
        'price-subtitle': 'Започнете безплатно, надградете когато ви трябва повече.',
        'toggle-monthly': 'Месечно',
        'toggle-yearly': 'Годишно',
        'save-badge': 'Спести 18%',
        'price-period-monthly': '/месец',
        'price-period-yearly': '/година',
        /* Free tier */
        'tier-free-name': 'Безплатен',
        'tier-free-period': '/завинаги',
        'tier-free-desc': 'Идеален за начало',
        'feat-docs-5': '5 Документа',
        'feat-storage-15': '15 МБ хранилище',
        'feat-scans-3': '3 ИИ сканирания',
        'feat-push': 'Push известия',
        'feat-support-std': 'Стандартна поддръжка',
        'feat-no-templates': 'Персонализирани шаблони',
        'feat-no-adfree': 'Без реклами',
        'btn-get-free': 'Започнете безплатно',
        /* Premium tier */
        'tier-premium-ribbon': 'Най-популярен',
        'tier-premium-name': 'Премиум',
        'tier-premium-desc': 'За напреднали потребители',
        'feat-docs-unl': '<strong>Неограничени</strong> документи',
        'feat-storage-5gb': '<strong>5 ГБ</strong> хранилище',
        'feat-scans-unl': '<strong>Неограничени</strong> ИИ сканирания',
        'feat-templates': 'Персонализирани шаблони',
        'feat-tmpl-lib': 'Пълна библиотека шаблони',
        'feat-adfree': 'Без реклами',
        'feat-support-pri': 'Приоритетна поддръжка',
        'btn-upgrade': 'Надградете до Премиум',
        /* Enterprise tier */
        'tier-enterprise-name': 'Корпоративен',
        'tier-enterprise-price': 'Очаквайте скоро',
        'tier-enterprise-desc': 'За екипи и организации',
        'feat-everything-unl': '<strong>Неограничено</strong> всичко',
        'feat-storage-unl': '<strong>Неограничено</strong> хранилище',
        'feat-team': 'Управление на екип',
        'feat-support-ded': 'Персонална поддръжка',
        'feat-sla': 'SLA гаранция',
        'btn-contact-sales': 'Свържете се',

        /* --- Security --- */
        'sec-tag': 'Сигурност',
        'sec-title': 'Корпоративна <span class="gradient-text">Сигурност</span>',
        'sec-subtitle': 'Вашите документи заслужават банково ниво на защита. Ние го осигуряваме.',
        'sec-1-title': 'Криптиране от край до край',
        'sec-1-desc': 'Всички данни са криптирани при пренос (TLS 1.3) и при съхранение (AES-256). Вашите документи са нечитаеми за никой друг.',
        'sec-2-title': 'Microsoft Entra ID',
        'sec-2-desc': 'Корпоративна автентикация чрез Azure Active Directory B2C. Включена многофакторна автентикация.',
        'sec-3-title': 'Azure Cloud инфраструктура',
        'sec-3-desc': 'Хостван в Microsoft Azure с автоматични резервни копия, георедундантност и SLA 99.9% активност.',
        'sec-4-title': 'GDPR съответствие',
        'sec-4-desc': 'Пълно съответствие с европейските регулации за защита на данните. Вашите данни, вашите права, винаги.',

        /* --- FAQ --- */
        'faq-tag': 'ЧЗВ',
        'faq-title': 'Често задавани <span class="gradient-text">Въпроси</span>',
        'faq-1-q': 'Какви типове документи може да управлява Warrancy?',
        'faq-1-a': 'Warrancy поддържа шест типа документи: Гаранции, Договори, Фактури, Сертификати, Шаблони и Файлове. Всеки тип има специализирани полета и функции за проследяване.',
        'faq-2-q': 'Как работи ИИ сканирането?',
        'faq-2-a': 'Просто снимайте документа или качете PDF. ИИ машината използва напреднала OCR технология за класифициране и автоматично извличане на ключови полета — имена, дати, суми, серийни номера — за около 3 секунди.',
        'faq-3-q': 'Сигурни ли са моите данни?',
        'faq-3-a': 'Абсолютно. Използваме Microsoft Entra ID (Azure AD B2C) за автентикация, TLS 1.3 при пренос, AES-256 при съхранение и Microsoft Azure с георедундантни резервни копия. Напълно GDPR съвместими сме.',
        'faq-4-q': 'Мога ли да използвам Warrancy на множество устройства?',
        'faq-4-a': 'Да! Warrancy работи на iOS, Android, Windows и macOS. Документите ви се синхронизират на всички устройства в реално време.',
        'faq-5-q': 'Какво се случва, когато документ предстои да изтече?',
        'faq-5-a': 'Warrancy следи всички срокове и изпраща push известия — 30 дни, 14 дни и 1 ден преди изтичане. Никога повече пропуснати срокове.',
        'faq-6-q': 'Мога ли да прекратя Премиум абонамента?',
        'faq-6-a': 'Да, можете да прекратите по всяко време чрез App Store или Google Play. Ще запазите Премиум достъп до края на текущия период. Документите ви остават недокоснати.',
        'faq-7-q': 'Какви езици се поддържат?',
        'faq-7-a': 'Warrancy поддържа английски и български, с още езици в бъдеще. ИИ скенерът може да обработва документи на множество езици.',

        /* --- Contact --- */
        'contact-tag': 'Контакти',
        'contact-title': 'Свържете се <span class="gradient-text">с нас</span>',
        'contact-subtitle': 'Имате въпрос, намерихте грешка или искате нова функция? Радваме се да чуем от вас.',
        'form-name-label': 'Вашето име',
        'form-name-ph': 'Иван Иванов',
        'form-email-label': 'Имейл адрес',
        'form-email-ph': 'ivan@example.com',
        'form-cat-label': 'Категория',
        'opt-bug': 'Доклад за грешка',
        'opt-feature': 'Заявка за функция',
        'opt-feedback': 'Обратна връзка',
        'opt-billing': 'Въпрос за плащане',
        'opt-other': 'Друго',
        'form-msg-label': 'Съобщение',
        'form-msg-ph': 'Опишете вашия проблем, идея или обратна връзка...',
        'form-attach': 'Прикачете снимка (по избор)',
        'btn-submit': 'Изпратете заявка',
        'ci-email-lbl': 'Имейл',
        'ci-location-lbl': 'Местоположение',
        'ci-response-lbl': 'Време за отговор',
        'ci-response-val': 'В рамките на 24 часа',
        'ci-why-title': 'Защо да се свържете?',
        'ci-reason-1': 'Докладвайте грешки',
        'ci-reason-2': 'Заявете нови функции',
        'ci-reason-3': 'Помощ с плащания',
        'ci-reason-4': 'Обратна връзка и идеи',
        'promo-title': 'Изтеглете Warrancy',
        'promo-sub': 'Налично за iOS и Android',
        'promo-btn': 'Изтеглете',

        /* --- Footer --- */
        'footer-brand-desc': 'Управление на документи с ИИ, което защитава най-важното.',
        'footer-location': 'София, България',
        'footer-product': 'Продукт',
        'footer-company': 'Компания',
        'footer-legal': 'Правно',
        'footer-about': 'За нас',
        'footer-privacy': 'Политика за поверителност',
        'footer-terms': 'Условия за ползване',
        'footer-gdpr': 'GDPR',
        'footer-copyright': '© 2026 Warrancy. Всички права запазени.',
    }
};

/* ============================================================
   Apply translations to the DOM
   ============================================================ */
function applyTranslations(lang) {
    const t = translations[lang];
    if (!t) return;

    /* Helper: set textContent on first matching element */
    const setText = (selector, key) => {
        const el = document.querySelector(selector);
        if (el && t[key] !== undefined) el.textContent = t[key];
    };

    /* Helper: set innerHTML on first matching element */
    const setHtml = (selector, key) => {
        const el = document.querySelector(selector);
        if (el && t[key] !== undefined) el.innerHTML = t[key];
    };

    /* ---- Nav ---- */
    const navLinks = document.querySelectorAll('.nav-links li a');
    const navKeys = ['nav-features', 'nav-works', 'nav-pricing', 'nav-security', 'nav-faq', 'nav-contact'];
    navLinks.forEach((a, i) => { if (navKeys[i]) a.textContent = t[navKeys[i]]; });
    setText('.nav-actions a.btn-outline', 'nav-cta');

    /* ---- Hero ---- */
    const heroBadge = document.querySelector('.hero-badge');
    if (heroBadge) {
        const dot = heroBadge.querySelector('.badge-dot');
        heroBadge.textContent = '';
        if (dot) heroBadge.appendChild(dot);
        heroBadge.insertAdjacentText('beforeend', '\n                    ' + t['hero-badge'] + '\n                ');
    }
    const titleLines = document.querySelectorAll('.hero-title .title-line');
    if (titleLines[0]) titleLines[0].textContent = t['hero-title-1'];
    if (titleLines[1]) titleLines[1].textContent = t['hero-title-2'];
    setText('.hero-subtitle', 'hero-subtitle');
    const heroCTASpans = document.querySelectorAll('.hero-cta .btn span');
    if (heroCTASpans[0]) heroCTASpans[0].textContent = t['hero-cta-primary'];
    if (heroCTASpans[1]) heroCTASpans[1].textContent = t['hero-cta-secondary'];
    const statLabels = document.querySelectorAll('.stat-label');
    ['stat-label-1', 'stat-label-2', 'stat-label-3'].forEach((k, i) => {
        if (statLabels[i]) statLabels[i].textContent = t[k];
    });

    /* ---- CTA section ---- */
    setHtml('.cta-content h2', 'cta-title');
    setText('.cta-content > p', 'cta-desc');
    const ctaSpans = document.querySelectorAll('.cta-buttons .btn span');
    if (ctaSpans[0]) ctaSpans[0].textContent = t['cta-ios'];
    if (ctaSpans[1]) ctaSpans[1].textContent = t['cta-android'];

    /* ---- Trust bar ---- */
    setText('.trust-text', 'trust-text');
    const trustSpans = document.querySelectorAll('.trust-item span');
    ['trust-homeowners', 'trust-businesses', 'trust-families', 'trust-freelancers', 'trust-enterprise'].forEach((k, i) => {
        if (trustSpans[i]) trustSpans[i].textContent = t[k];
    });

    /* ---- Features ---- */
    setText('.features .section-tag', 'feat-tag');
    setHtml('.features .section-title', 'feat-title');
    setText('.features .section-subtitle', 'feat-subtitle');
    setText('[data-feature="scan"] h3', 'feat-scan-title');
    setText('[data-feature="scan"] .bento-content > p', 'feat-scan-desc');
    setText('[data-feature="track"] h3', 'feat-track-title');
    setText('[data-feature="track"] .bento-content > p', 'feat-track-desc');
    setText('[data-feature="types"] h3', 'feat-types-title');
    setText('[data-feature="types"] .bento-content > p', 'feat-types-desc');
    setText('[data-feature="notify"] h3', 'feat-notify-title');
    setText('[data-feature="notify"] .bento-content > p', 'feat-notify-desc');
    /* Templates h3 contains a premium-tag span */
    const tmplH3 = document.querySelector('[data-feature="templates"] h3');
    if (tmplH3 && t['feat-tmpl-title']) {
        const premTag = tmplH3.querySelector('.premium-tag');
        tmplH3.textContent = t['feat-tmpl-title'] + ' ';
        if (premTag) tmplH3.appendChild(premTag);
    }
    setText('[data-feature="templates"] .bento-content > p', 'feat-tmpl-desc');
    /* Files card */
    setText('[data-feature="files"] h3', 'feat-files-title');
    setText('[data-feature="files"] .files-text-col > p', 'feat-files-desc');
    const fwpPills = document.querySelectorAll('.fwp-pill');
    ['fwp-receipts','fwp-civil','fwp-inspection','fwp-vignette','fwp-reg','fwp-more'].forEach((k, i) => {
        if (fwpPills[i]) fwpPills[i].textContent = t[k];
    });
    const fgrHdrs = document.querySelectorAll('.files-group-hdr');
    ['files-receipts-label','files-car-label'].forEach((k, i) => {
        if (fgrHdrs[i] && t[k]) {
            const icon = fgrHdrs[i].querySelector('svg');
            const count = fgrHdrs[i].querySelector('.fgr-count');
            fgrHdrs[i].textContent = t[k];
            if (icon) fgrHdrs[i].prepend(icon);
            if (count) fgrHdrs[i].appendChild(count);
        }
    });
    /* Scan result labels */
    const srLabels = document.querySelectorAll('.sr-label');
    ['sr-label-type', 'sr-label-product', 'sr-label-expires', 'sr-label-store', 'sr-label-serial', 'sr-label-status'].forEach((k, i) => {
        if (srLabels[i]) srLabels[i].textContent = t[k];
    });
    /* Car document item names */
    setText('.car-name-civil', 'car-name-civil');
    setText('.car-name-inspection', 'car-name-inspection');
    setText('.car-name-vignette', 'car-name-vignette');
    setText('.car-name-reg', 'car-name-reg');
    const srTypeVal = document.querySelector('.scan-results .sr-item:first-child .sr-value');
    if (srTypeVal) srTypeVal.textContent = t['sr-val-type'];
    const srActiveVal = document.querySelector('.sr-active');
    if (srActiveVal) srActiveVal.textContent = t['sr-val-active'];
    setText('.sr-conf-label', 'sr-conf-label');
    /* Status bar */
    const sbItems = document.querySelectorAll('.sb-item');
    ['sb-active', 'sb-expiring', 'sb-expired'].forEach((k, i) => {
        if (sbItems[i]) {
            const dot = sbItems[i].querySelector('.sb-dot');
            sbItems[i].textContent = t[k];
            if (dot) sbItems[i].prepend(dot);
        }
    });
    /* Doc type chips */
    const dtChips = document.querySelectorAll('.dt-chip');
    ['dt-warranty', 'dt-contract', 'dt-invoice', 'dt-cert', 'dt-file', 'dt-tmpl'].forEach((k, i) => {
        if (dtChips[i] && t[k]) {
            const svgSpan = dtChips[i].querySelector('.dt-svg');
            dtChips[i].textContent = t[k];
            if (svgSpan) dtChips[i].prepend(svgSpan);
        }
    });
    /* Notify bubbles */
    const nbTitles = document.querySelectorAll('.nb-text strong');
    const nbSubs = document.querySelectorAll('.nb-text span');
    ['nb-1-title', 'nb-2-title', 'nb-3-title', 'nb-4-title'].forEach((k, i) => {
        if (nbTitles[i]) nbTitles[i].textContent = t[k];
    });
    ['nb-1-sub', 'nb-2-sub', 'nb-3-sub', 'nb-4-sub'].forEach((k, i) => {
        if (nbSubs[i]) nbSubs[i].textContent = t[k];
    });
    /* Notify settings rows */
    const nsRows = document.querySelectorAll('.ns-row span:nth-child(2)');
    ['ns-row-30', 'ns-row-14', 'ns-row-1'].forEach((k, i) => {
        if (nsRows[i]) nsRows[i].textContent = t[k];
    });

    /* ---- How It Works ---- */
    setText('.how-it-works .section-tag', 'hiw-tag');
    setHtml('.how-it-works .section-title', 'hiw-title');
    setText('.how-it-works .section-subtitle', 'hiw-subtitle');
    setText('.step[data-step="1"] h3', 'step1-title');
    setText('.step[data-step="1"] p', 'step1-desc');
    setText('.step[data-step="2"] h3', 'step2-title');
    setText('.step[data-step="2"] p', 'step2-desc');
    setText('.step[data-step="3"] h3', 'step3-title');
    setText('.step[data-step="3"] p', 'step3-desc');
    /* Extracted field labels (si-field has SVG + text node) */
    const siFields = document.querySelectorAll('.si-extracted-fields .si-field');
    ['si-field-1', 'si-field-2', 'si-field-3'].forEach((k, i) => {
        if (!siFields[i] || !t[k]) return;
        const svg = siFields[i].querySelector('svg');
        siFields[i].textContent = '';
        if (svg) siFields[i].appendChild(svg);
        siFields[i].insertAdjacentText('beforeend', ' ' + t[k]);
    });
    /* Org type names */
    const orgNames = document.querySelectorAll('.si-org-type-name');
    ['org-warranties', 'org-contracts', 'org-invoices', 'org-certs', 'org-files'].forEach((k, i) => {
        if (orgNames[i] && t[k]) orgNames[i].textContent = t[k];
    });
    /* Timeline items */
    const tlSpans = document.querySelectorAll('.si-tl-item span');
    ['si-tl-30', 'si-tl-14', 'si-tl-1'].forEach((k, i) => {
        if (tlSpans[i] && t[k]) tlSpans[i].textContent = t[k];
    });

    /* ---- Architecture ---- */
    setText('.diagram-section .section-tag', 'arch-tag');
    setHtml('.diagram-section .section-title', 'arch-title');
    setText('.diagram-section .section-subtitle', 'arch-subtitle');
    setText('.arch-user span', 'arch-you');
    setText('.arch-app span', 'arch-app');
    setText('.arch-api span', 'arch-api');
    setText('.arch-ai span', 'arch-ai');
    setText('.arch-db span', 'arch-db');
    setText('.arch-notify span', 'arch-notify');

    /* ---- Pricing ---- */
    setText('.pricing .section-tag', 'price-tag');
    setHtml('.pricing .section-title', 'price-title');
    setText('.pricing .section-subtitle', 'price-subtitle');
    /* Billing toggle labels */
    const monthlyLabel = document.querySelector('.toggle-label[data-period="monthly"]');
    if (monthlyLabel) monthlyLabel.textContent = t['toggle-monthly'];
    const yearlyLabel = document.querySelector('.toggle-label[data-period="yearly"]');
    if (yearlyLabel) {
        const badge = yearlyLabel.querySelector('.save-badge');
        yearlyLabel.textContent = t['toggle-yearly'] + ' ';
        if (badge) {
            badge.textContent = t['save-badge'];
            yearlyLabel.appendChild(badge);
        }
    }
    /* Update price period data attributes and visible text */
    const billingActive = document.getElementById('billingToggle')?.classList.contains('active') || false;
    document.querySelectorAll('.price-period[data-monthly]').forEach(el => {
        el.dataset.monthly = t['price-period-monthly'];
        el.dataset.yearly = t['price-period-yearly'];
        el.textContent = billingActive ? t['price-period-yearly'] : t['price-period-monthly'];
    });

    /* Helper for pricing feature list items */
    const updateFeatureList = (tierSelector, keys) => {
        const tier = document.querySelector(tierSelector);
        if (!tier) return;
        tier.querySelectorAll('.pc-features li').forEach((li, i) => {
            if (!keys[i] || !t[keys[i]]) return;
            const svg = li.querySelector('svg');
            const clonedSvg = svg ? svg.cloneNode(true) : null;
            li.innerHTML = '';
            if (clonedSvg) li.appendChild(clonedSvg);
            li.insertAdjacentHTML('beforeend', ' ' + t[keys[i]]);
        });
    };

    setText('.pricing-card[data-tier="free"] h3', 'tier-free-name');
    setText('.pricing-card[data-tier="free"] .price-period', 'tier-free-period');
    setText('.pricing-card[data-tier="free"] .pc-desc', 'tier-free-desc');
    updateFeatureList('.pricing-card[data-tier="free"]', ['feat-docs-5', 'feat-storage-15', 'feat-scans-3', 'feat-push', 'feat-support-std', 'feat-no-templates', 'feat-no-adfree']);
    setText('.pricing-card[data-tier="free"] .btn', 'btn-get-free');

    setText('.pricing-card[data-tier="premium"] .pc-ribbon', 'tier-premium-ribbon');
    setText('.pricing-card[data-tier="premium"] h3', 'tier-premium-name');
    setText('.pricing-card[data-tier="premium"] .pc-desc', 'tier-premium-desc');
    updateFeatureList('.pricing-card[data-tier="premium"]', ['feat-docs-unl', 'feat-storage-5gb', 'feat-scans-unl', 'feat-templates', 'feat-tmpl-lib', 'feat-adfree', 'feat-support-pri']);
    setText('.pricing-card[data-tier="premium"] .btn', 'btn-upgrade');

    setText('.pricing-card[data-tier="enterprise"] h3', 'tier-enterprise-name');
    setText('.pricing-card[data-tier="enterprise"] .coming-soon-price', 'tier-enterprise-price');
    setText('.pricing-card[data-tier="enterprise"] .pc-desc', 'tier-enterprise-desc');
    updateFeatureList('.pricing-card[data-tier="enterprise"]', ['feat-everything-unl', 'feat-storage-unl', 'feat-scans-unl', 'feat-templates', 'feat-team', 'feat-support-ded', 'feat-sla']);
    setText('.pricing-card[data-tier="enterprise"] .btn', 'btn-contact-sales');

    /* ---- Security ---- */
    setText('.security .section-tag', 'sec-tag');
    setHtml('.security .section-title', 'sec-title');
    setText('.security .section-subtitle', 'sec-subtitle');
    const secKeys = [['sec-1-title', 'sec-1-desc'], ['sec-2-title', 'sec-2-desc'], ['sec-3-title', 'sec-3-desc'], ['sec-4-title', 'sec-4-desc']];
    document.querySelectorAll('.security-card').forEach((card, i) => {
        if (!secKeys[i]) return;
        const h3 = card.querySelector('h3');
        const p = card.querySelector('p');
        if (h3) h3.textContent = t[secKeys[i][0]];
        if (p) p.textContent = t[secKeys[i][1]];
    });

    /* ---- FAQ ---- */
    setText('.faq .section-tag', 'faq-tag');
    setHtml('.faq .section-title', 'faq-title');
    const faqKeys = [['faq-1-q', 'faq-1-a'], ['faq-2-q', 'faq-2-a'], ['faq-3-q', 'faq-3-a'], ['faq-4-q', 'faq-4-a'], ['faq-5-q', 'faq-5-a'], ['faq-6-q', 'faq-6-a'], ['faq-7-q', 'faq-7-a']];
    document.querySelectorAll('.faq-item').forEach((item, i) => {
        if (!faqKeys[i]) return;
        const qSpan = item.querySelector('.faq-question span');
        const aP = item.querySelector('.faq-answer p');
        if (qSpan) qSpan.textContent = t[faqKeys[i][0]];
        if (aP) aP.textContent = t[faqKeys[i][1]];
    });

    /* ---- Contact ---- */
    setText('.contact-section .section-tag', 'contact-tag');
    setHtml('.contact-section .section-title', 'contact-title');
    setText('.contact-section .section-subtitle', 'contact-subtitle');
    /* Form labels */
    const nameLabel = document.querySelector('label[for="supportName"]');
    if (nameLabel) nameLabel.textContent = t['form-name-label'];
    const emailLabel = document.querySelector('label[for="supportEmail"]');
    if (emailLabel) emailLabel.textContent = t['form-email-label'];
    const catLabel = document.querySelector('label[for="supportType"]');
    if (catLabel) catLabel.textContent = t['form-cat-label'];
    const msgLabel = document.querySelector('label[for="supportMessage"]');
    if (msgLabel) msgLabel.textContent = t['form-msg-label'];
    /* Placeholders */
    const nameInput = document.getElementById('supportName');
    if (nameInput) nameInput.placeholder = t['form-name-ph'];
    const emailInput = document.getElementById('supportEmail');
    if (emailInput) emailInput.placeholder = t['form-email-ph'];
    const msgInput = document.getElementById('supportMessage');
    if (msgInput) msgInput.placeholder = t['form-msg-ph'];
    /* Select options */
    const supportType = document.getElementById('supportType');
    if (supportType) {
        const optKeys = ['opt-bug', 'opt-feature', 'opt-feedback', 'opt-billing', 'opt-other'];
        supportType.querySelectorAll('option').forEach((opt, i) => {
            if (optKeys[i] && t[optKeys[i]]) opt.textContent = t[optKeys[i]];
        });
    }
    /* Attach label (has inline SVG) */
    const attachLabel = document.querySelector('.attach-label');
    if (attachLabel) {
        const svg = attachLabel.querySelector('svg');
        attachLabel.textContent = '';
        if (svg) attachLabel.appendChild(svg);
        attachLabel.insertAdjacentText('beforeend', '\n                                ' + t['form-attach'] + '\n                            ');
    }
    /* Submit button (has inline SVG) */
    const submitBtn = document.querySelector('.submit-btn');
    if (submitBtn) {
        const svg = submitBtn.querySelector('svg');
        submitBtn.textContent = '';
        if (svg) submitBtn.appendChild(svg);
        submitBtn.insertAdjacentText('beforeend', '\n            ' + t['btn-submit'] + '\n        ');
    }
    /* CI contact info items */
    const ciStrongs = document.querySelectorAll('.ci-item > div:last-child strong');
    if (ciStrongs[0]) ciStrongs[0].textContent = t['ci-email-lbl'];
    if (ciStrongs[1]) ciStrongs[1].textContent = t['ci-location-lbl'];
    if (ciStrongs[2]) ciStrongs[2].textContent = t['ci-response-lbl'];
    /* Response time value (text node after <br>) */
    const responseDiv = document.querySelectorAll('.ci-item > div:last-child')[2];
    if (responseDiv) {
        for (const node of responseDiv.childNodes) {
            if (node.nodeType === 3 && node.textContent.trim()) {
                node.textContent = t['ci-response-val'];
                break;
            }
        }
    }
    setText('.ci-section-title', 'ci-why-title');
    const ciReasonSpans = document.querySelectorAll('.ci-reason span');
    ['ci-reason-1', 'ci-reason-2', 'ci-reason-3', 'ci-reason-4'].forEach((k, i) => {
        if (ciReasonSpans[i] && t[k]) ciReasonSpans[i].textContent = t[k];
    });
    const promoStrong = document.querySelector('.ci-promo-text strong');
    if (promoStrong) promoStrong.textContent = t['promo-title'];
    const promoSpan = document.querySelector('.ci-promo-text span');
    if (promoSpan) promoSpan.textContent = t['promo-sub'];
    setText('.ci-promo-btn', 'promo-btn');

    /* ---- Footer ---- */
    const brandDesc = document.querySelector('.footer-brand > p:not(.footer-location)');
    if (brandDesc) brandDesc.textContent = t['footer-brand-desc'];
    /* Footer location (has inline SVG) */
    const footerLoc = document.querySelector('.footer-location');
    if (footerLoc) {
        const svg = footerLoc.querySelector('svg');
        footerLoc.innerHTML = '';
        if (svg) footerLoc.appendChild(svg);
        footerLoc.insertAdjacentText('beforeend', t['footer-location']);
    }
    /* Footer column headings */
    const footerH4s = document.querySelectorAll('.footer-links h4');
    ['footer-product', 'footer-company', 'footer-legal'].forEach((k, i) => {
        if (footerH4s[i] && t[k]) footerH4s[i].textContent = t[k];
    });
    /* Product column links */
    const footerCols = document.querySelectorAll('.footer-links');
    const productLinks = footerCols[0] ? footerCols[0].querySelectorAll('a') : [];
    ['nav-features', 'nav-pricing', 'nav-security', 'nav-faq'].forEach((k, i) => {
        if (productLinks[i] && t[k]) productLinks[i].textContent = t[k];
    });
    /* Company column links */
    const companyLinks = footerCols[1] ? footerCols[1].querySelectorAll('a') : [];
    ['footer-about', 'nav-contact', 'nav-security'].forEach((k, i) => {
        if (companyLinks[i] && t[k]) companyLinks[i].textContent = t[k];
    });
    /* Legal column links */
    const legalLinks = footerCols[2] ? footerCols[2].querySelectorAll('a') : [];
    ['footer-privacy', 'footer-terms', 'nav-security', 'footer-gdpr'].forEach((k, i) => {
        if (legalLinks[i] && t[k]) legalLinks[i].textContent = t[k];
    });
    /* Copyright */
    const copyright = document.querySelector('.footer-bottom > p');
    if (copyright) copyright.textContent = t['footer-copyright'];

    /* ---- Page lang attribute ---- */
    document.documentElement.lang = lang;
}

/* ============================================================
   Initialise on DOM ready
   ============================================================ */
document.addEventListener('DOMContentLoaded', () => {
    const savedLang = localStorage.getItem('warrancy-lang') || 'en';

    /* Position the sliding pill to match the active button */
    function positionSlider(toggle, activeBtn) {
        const slider = toggle.querySelector('.lang-slider');
        if (!slider) return;
        slider.style.width  = activeBtn.offsetWidth + 'px';
        slider.style.transform = 'translateX(' + (activeBtn.offsetLeft - 3) + 'px)';
    }

    /* Apply saved language */
    applyTranslations(savedLang);

    /* Sync toggle buttons + slider */
    document.querySelectorAll('.lang-toggle').forEach(toggle => {
        toggle.querySelectorAll('.lang-btn').forEach(btn => {
            btn.classList.toggle('lang-active', btn.dataset.lang === savedLang);
        });
        const activeBtn = toggle.querySelector('.lang-btn.lang-active');
        if (activeBtn) positionSlider(toggle, activeBtn);
    });

    /* Lang button click handler */
    document.querySelectorAll('.lang-btn').forEach(btn => {
        btn.addEventListener('click', () => {
            const lang = btn.dataset.lang;
            applyTranslations(lang);
            const toggle = btn.closest('.lang-toggle');
            toggle.querySelectorAll('.lang-btn').forEach(b =>
                b.classList.toggle('lang-active', b.dataset.lang === lang));
            positionSlider(toggle, btn);
            localStorage.setItem('warrancy-lang', lang);
        });
    });
});
