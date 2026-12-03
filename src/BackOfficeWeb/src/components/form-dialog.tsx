import {
  createContext,
  useCallback,
  useContext,
  useMemo,
  type FormEventHandler,
  type ReactNode,
} from "react";
import { useLocation, useNavigate, useOutlet } from "react-router";
import { ErrorState } from "@/components/common";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "cn";
import { dialogBody, dialogHeaderBar } from "@/lib/dialog";
import { t } from "@/lib/i18n";

/*
  Add/edit screens open as dialogs on top of their list. They keep their own URL
  (/products/new, /products/24…), so links, refresh and the browser Back button work:
  the list route renders <Outlet />, the child route wraps the form in <RouteDialog>.
*/

type RouteDialogValue = {
  close: () => void;
  replacePath: (pathname: string) => void;
};
const RouteDialogContext = createContext<RouteDialogValue | null>(null);

/** close() for the dialog the current form lives in. */
export function useRouteDialog(): RouteDialogValue {
  const value = useContext(RouteDialogContext);
  if (!value)
    throw new Error("useRouteDialog must be used inside <RouteDialog>");
  return value;
}

const SIZES = {
  md: "sm:max-w-lg",
  lg: "sm:max-w-3xl",
  xl: "sm:max-w-6xl",
  // Content-heavy forms/details (product, order, rich-text pages): almost the whole viewport.
  full: "h-[calc(100svh-2rem)] sm:max-w-[calc(100vw-2rem)]",
} as const;

/**
 * Route element for an add/edit dialog. `up` = how many path segments lead back to the list
 * (products/new → 1, widgets/:type/:id → 2), used when the page was opened directly.
 */
export function RouteDialog({
  up = 1,
  size = "lg",
  children,
}: {
  up?: number;
  size?: keyof typeof SIZES;
  children: ReactNode;
}) {
  const navigate = useNavigate();
  const location = useLocation();
  const openedDirectly =
    location.key === "default" || location.state?.dialogOpenedDirectly === true;
  const close = useCallback(() => {
    if (!openedDirectly) {
      navigate(-1);
      return;
    }
    const parts = location.pathname.split("/").filter(Boolean);
    navigate(
      {
        pathname: `/${parts.slice(0, Math.max(parts.length - up, 0)).join("/")}`,
        search: location.search,
      },
      { replace: true },
    );
  }, [openedDirectly, location.pathname, location.search, navigate, up]);
  const replacePath = useCallback(
    (pathname: string) => {
      navigate(
        { pathname, search: location.search },
        {
          replace: true,
          state: { ...location.state, dialogOpenedDirectly: openedDirectly },
        },
      );
    },
    [location.search, location.state, navigate, openedDirectly],
  );
  const value = useMemo(() => ({ close, replacePath }), [close, replacePath]);
  // A child route of a dialog route is a nested dialog (e.g. "Tạo vận đơn" over the order detail).
  const nested = useOutlet();

  return (
    <RouteDialogContext.Provider value={value}>
      <Dialog open onOpenChange={(open) => !open && close()}>
        <DialogContent
          className={cn(
            "max-h-[calc(100svh-2rem)] grid-rows-[auto_minmax(0,1fr)_auto]",
            SIZES[size],
          )}
        >
          {children}
        </DialogContent>
      </Dialog>
      {nested}
    </RouteDialogContext.Provider>
  );
}

/** Header, scrolling body and footer (Huỷ + submit) of a dialog form. `extra` goes to the left of the footer. */
export function DialogForm({
  title,
  description,
  onSubmit,
  submitting,
  submitLabel = t("Lưu thay đổi"),
  continueLabel,
  submitDisabled,
  extra,
  children,
}: {
  title: ReactNode;
  description?: ReactNode;
  onSubmit: FormEventHandler<HTMLFormElement>;
  submitting?: boolean;
  submitLabel?: string;
  continueLabel?: string;
  submitDisabled?: boolean;
  extra?: ReactNode;
  children: ReactNode;
}) {
  const { close } = useRouteDialog();
  return (
    <form onSubmit={onSubmit} noValidate className="contents">
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{title}</DialogTitle>
        {description ? (
          <DialogDescription>{description}</DialogDescription>
        ) : null}
      </DialogHeader>
      <div className={dialogBody}>{children}</div>
      <DialogFooter>
        {extra ? (
          <div className="flex flex-wrap gap-2 sm:mr-auto">{extra}</div>
        ) : null}
        <Button type="button" variant="outline" onClick={close}>
          {t("Huỷ")}
        </Button>
        <Button type="submit" disabled={submitting || submitDisabled}>
          {submitting ? t("Đang lưu…") : submitLabel}
        </Button>
        {continueLabel && (
          <Button
            type="submit"
            name="intent"
            value="continue"
            variant="outline"
            disabled={submitting || submitDisabled}
          >
            {continueLabel}
          </Button>
        )}
      </DialogFooter>
    </form>
  );
}

/** Read-only detail view in a route dialog: header, scrolling body, footer with `actions` and "Đóng". */
export function DialogView({
  title,
  description,
  actions,
  children,
}: {
  title: ReactNode;
  description?: ReactNode;
  actions?: ReactNode;
  children: ReactNode;
}) {
  const { close } = useRouteDialog();
  return (
    <>
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{title}</DialogTitle>
        {description ? (
          <DialogDescription>{description}</DialogDescription>
        ) : null}
      </DialogHeader>
      <div className={dialogBody}>{children}</div>
      <DialogFooter>
        {actions ? (
          <div className="flex flex-wrap gap-2 sm:mr-auto">{actions}</div>
        ) : null}
        <Button type="button" variant="outline" onClick={close}>
          {t("Đóng")}
        </Button>
      </DialogFooter>
    </>
  );
}

/** Loading / error state while a dialog form fetches its record. */
export function DialogLoading({
  title,
  error,
}: {
  title: ReactNode;
  error?: unknown;
}) {
  return (
    <>
      <DialogHeader className={dialogHeaderBar}>
        <DialogTitle>{title}</DialogTitle>
      </DialogHeader>
      {error ? (
        <ErrorState error={error} />
      ) : (
        <Skeleton className="h-64 w-full" />
      )}
    </>
  );
}
