window.bridge = {
    erTouch: () => matchMedia('(pointer: coarse)').matches,
    // Kun hvis elementet ikke allerede kan ses helt; et klæbende bord på en bred skærm bliver stående.
    scrollTil: id => {
        const e = document.getElementById(id);
        const r = e?.getBoundingClientRect();
        if (r && (r.top < 0 || r.bottom > innerHeight)) e.scrollIntoView({ block: 'start', behavior: 'smooth' });
    },
    visDialog: dialog => dialog?.showModal(),
};
