window.shopEaseCartStorage = {
    get: function (key) {
        try {
            return localStorage.getItem(key);
        } catch (error) {
            return null;
        }
    },
    set: function (key, value) {
        try {
            localStorage.setItem(key, value);
        } catch (error) {
        }
    },
    remove: function (key) {
        try {
            localStorage.removeItem(key);
        } catch (error) {
        }
    }
};
