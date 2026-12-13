import { createApp } from "vue";
import vuetify from "@/plugins/vuetify";
import "@/styles/base.css";

import App from "./App.vue";

createApp(App).use(vuetify).mount("#app");
