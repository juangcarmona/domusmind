import { loginReturnPath } from "./loginReturnPath";
import { useLocation, useNavigate } from "react-router-dom";
import { LoginPage } from "../features/auth/pages/LoginPage";

/**
 * Unauthenticated app route. New accounts are created through first-run setup
 * or household member provisioning, not public self-registration.
 */
export function UnauthRoutes() {
  const nav = useNavigate();
  const location = useLocation();

  return (
    <LoginPage
      onSuccess={() => nav(loginReturnPath(location.pathname, location.search), { replace: true })}
    />
  );
}
