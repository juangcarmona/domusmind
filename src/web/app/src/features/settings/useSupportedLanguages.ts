import { useEffect } from "react";
import { useAppDispatch, useAppSelector } from "../../store/hooks";
import { fetchSupportedLanguages } from "../../store/languagesSlice";

export function useSupportedLanguages() {
  const dispatch = useAppDispatch();
  const status = useAppSelector(state => state.languages.status);

  useEffect(() => {
    if (status === "idle") dispatch(fetchSupportedLanguages());
  }, [dispatch, status]);
}
