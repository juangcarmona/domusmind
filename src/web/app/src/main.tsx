import { loadAuthMode } from "./auth/authMode";
import { StrictMode } from "react";
import { createRoot } from "react-dom/client";
import { Provider } from "react-redux";
import { store } from "./store/index";
import "./i18n/index"; // initialise i18next before rendering
import "./styles/index.css";
import App from "./App.tsx";

loadAuthMode().then(() => createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <Provider store={store}>
      <App />
    </Provider>
  </StrictMode>,
)).catch(() => {
  const root = document.getElementById("root")!;
  root.setAttribute("role", "alert");
  root.textContent = "DomusMind: no se puede comprobar el acceso. Recarga la página para volver a intentarlo. / Unable to check sign-in. Reload to try again.";
});
