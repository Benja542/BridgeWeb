window.bridge = {
    erTouch: () => matchMedia('(pointer: coarse)').matches,
    scrollTil: id => document.getElementById(id)?.scrollIntoView({ block: 'start', behavior: 'smooth' }),
    visDialog: dialog => dialog?.showModal(),
};
