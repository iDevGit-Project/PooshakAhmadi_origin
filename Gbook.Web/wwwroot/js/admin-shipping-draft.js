(() => {
    const form = document.getElementById("shipping-rate-form");
    if (!form) return;

    const field = id => document.getElementById("shipping-" + id);
    const scope = field("scope");
    const province = field("province");
    const city = field("city");
    const save = field("save-rate");
    const provinces = new Map();
    let locationsReady = false;

    function updateCities() {
        const cities = provinces.get(province.value)?.cities ?? [];
        city.replaceChildren(new Option("شهر را انتخاب کنید", ""));
        for (const entry of cities) city.add(new Option(entry.label, entry.code));
    }

    function updateScope() {
        const hasProvince = scope.value !== "Country";
        const hasCity = scope.value === "City";
        field("province-field").hidden = !hasProvince;
        field("city-field").hidden = !hasCity;
        province.disabled = !hasProvince || !locationsReady;
        city.disabled = !hasCity || !locationsReady;
        province.required = hasProvince;
        city.required = hasCity;
        save.disabled = hasProvince && !locationsReady;
    }

    scope.addEventListener("change", updateScope);
    province.addEventListener("change", updateCities);
    updateScope();

    async function loadLocations() {
        try {
            const response = await fetch(form.dataset.locationsUrl);
            if (!response.ok) throw new Error();
            const locations = await response.json();
            province.replaceChildren(new Option("استان را انتخاب کنید", ""));
            for (const entry of locations.provinces) {
                provinces.set(entry.code, entry);
                province.add(new Option(entry.name, entry.code));
            }
            province.value = form.dataset.province || "";
            updateCities();
            city.value = form.dataset.city || "";
            locationsReady = true;
        } catch {
            const message = field("message");
            message.textContent = "فهرست استان‌ها و شهرها بارگذاری نشد. صفحه را دوباره بارگذاری کنید.";
            message.hidden = false;
        }
        updateScope();
    }

    loadLocations();
})();
