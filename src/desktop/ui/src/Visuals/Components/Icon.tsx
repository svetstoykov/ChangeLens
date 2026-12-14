import type { ReactNode } from "react";

export type IconName =
  | "alertOctagon"
  | "arrowLeft"
  | "arrowRight"
  | "branch"
  | "check"
  | "chevronDown"
  | "chevronRight"
  | "commit"
  | "compare"
  | "conflict"
  | "copy"
  | "currentChange"
  | "detached"
  | "externalLink"
  | "file"
  | "folder"
  | "history"
  | "info"
  | "layers"
  | "logo"
  | "menu"
  | "moon"
  | "panelRight"
  | "play"
  | "refresh"
  | "search"
  | "shield"
  | "sliders"
  | "sun"
  | "warning"
  | "x"
  | "xCircle";

interface IconProps {
  readonly name: IconName;
  readonly className?: string;
}

export function Icon({ name, className }: IconProps) {
  const classes = className ? `icon ${className}` : "icon";

  return (
    <svg
      className={classes}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.75"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      <IconGlyph name={name} />
    </svg>
  );
}

function IconGlyph({ name }: { readonly name: IconName }): ReactNode {
  switch (name) {
    case "alertOctagon":
      return (
        <>
          <polygon points="7.86 2 16.14 2 22 7.86 22 16.14 16.14 22 7.86 22 2 16.14 2 7.86 7.86 2" />
          <path d="M12 8v4M12 16h.01" />
        </>
      );
    case "arrowLeft":
      return <path d="M19 12H5M12 19l-7-7 7-7" />;
    case "arrowRight":
      return <path d="M5 12h14M12 5l7 7-7 7" />;
    case "branch":
      return (
        <>
          <circle cx="6" cy="5.5" r="2.25" />
          <circle cx="18" cy="6.5" r="2.25" />
          <circle cx="6" cy="18.5" r="2.25" />
          <path d="M6 7.75v8.5M18 8.75a6.25 6.25 0 0 1-6.25 6.25H6" />
        </>
      );
    case "check":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="m8.5 12.2 2.3 2.3 4.8-5" />
        </>
      );
    case "chevronDown":
      return <path d="m6 9 6 6 6-6" />;
    case "chevronRight":
      return <path d="m9 6 6 6-6 6" />;
    case "commit":
      return (
        <>
          <circle cx="12" cy="12" r="3.5" />
          <path d="M3 12h5.5M15.5 12H21" />
        </>
      );
    case "compare":
      return (
        <>
          <path d="M7 4v14M4 15l3 3 3-3M17 20V6M14 9l3-3 3 3" />
        </>
      );
    case "conflict":
      return (
        <>
          <circle cx="6" cy="5" r="2" />
          <circle cx="6" cy="19" r="2" />
          <path d="M6 7v10M18 6l-6 6 6 6" />
        </>
      );
    case "copy":
      return (
        <>
          <rect x="9" y="9" width="12" height="12" rx="2" />
          <path d="M5 15H4a1.5 1.5 0 0 1-1.5-1.5v-9A1.5 1.5 0 0 1 4 3h9a1.5 1.5 0 0 1 1.5 1.5V6" />
        </>
      );
    case "currentChange":
      return (
        <>
          <rect x="3" y="4" width="7" height="6" rx="1.5" />
          <rect x="14" y="14" width="7" height="6" rx="1.5" />
          <path d="M10 7h3a2 2 0 0 1 2 2v5M14 17h-3a2 2 0 0 1-2-2v-5" />
        </>
      );
    case "detached":
      return (
        <>
          <circle cx="6" cy="6" r="2" />
          <circle cx="18" cy="18" r="2" />
          <path d="M7.5 7.5 16.5 16.5" strokeDasharray="2.5 2.5" />
          <path d="m15 6 3-3 3 3M18 3v7" />
        </>
      );
    case "externalLink":
      return (
        <path d="M15 3h6v6M10 14 21 3M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6" />
      );
    case "file":
      return (
        <>
          <path d="M6 3h8l4 4v14H6z" />
          <path d="M14 3v5h5M9 13h6M9 17h6" />
        </>
      );
    case "folder":
      return (
        <>
          <path d="M3 6.5a2 2 0 0 1 2-2h4.6l2 2H19a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-11Z" />
        </>
      );
    case "info":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="M12 11v5M12 8h.01" />
        </>
      );
    case "history":
      return (
        <>
          <path d="M3 3v5h5" />
          <path d="M3.05 13A9 9 0 1 0 6 5.3L3 8" />
          <path d="M12 7v5l3 2" />
        </>
      );
    case "layers":
      return (
        <>
          <polygon points="12 2.5 2.5 7.5 12 12.5 21.5 7.5 12 2.5" />
          <polyline points="2.5 12.5 12 17.5 21.5 12.5" />
          <polyline points="2.5 17 12 22 21.5 17" />
        </>
      );
    case "logo":
      return (
        <>
          <circle cx="10.5" cy="10.5" r="6.5" />
          <path d="m15.3 15.3 4.7 4.7M8 10.5h5M10.5 8v5" />
        </>
      );
    case "menu":
      return <path d="M4 6h16M4 12h16M4 18h16" />;
    case "moon":
      return <path d="M20 15.2A8.5 8.5 0 0 1 8.8 4 8.5 8.5 0 1 0 20 15.2Z" />;
    case "panelRight":
      return (
        <>
          <rect x="3" y="3" width="18" height="18" rx="2" />
          <path d="M15 3v18" />
        </>
      );
    case "play":
      return <polygon points="6.5 4.5 19.5 12 6.5 19.5 6.5 4.5" />;
    case "refresh":
      return (
        <>
          <path d="M20 11a8 8 0 0 0-14.7-4.4L3 10" />
          <path d="M3 5v5h5M4 13a8 8 0 0 0 14.7 4.4L21 14" />
          <path d="M21 19v-5h-5" />
        </>
      );
    case "search":
      return (
        <>
          <circle cx="11" cy="11" r="7" />
          <path d="m20.5 20.5-4.3-4.3" />
        </>
      );
    case "shield":
      return (
        <>
          <path d="M12 3 5 6v5c0 4.6 2.8 8.2 7 10 4.2-1.8 7-5.4 7-10V6l-7-3Z" />
          <path d="m9 12 2 2 4-4" />
        </>
      );
    case "sliders":
      return (
        <>
          <path d="M21 5h-7M10 5H3M21 12h-9M8 12H3M21 19h-5M12 19H3" />
          <path d="M14 2.5v5M8 9.5v5M16 16.5v5" />
        </>
      );
    case "sun":
      return (
        <>
          <circle cx="12" cy="12" r="3.75" />
          <path d="M12 2.5v2M12 19.5v2M5.3 5.3l1.4 1.4M17.3 17.3l1.4 1.4M2.5 12h2M19.5 12h2M5.3 18.7l1.4-1.4M17.3 6.7l1.4-1.4" />
        </>
      );
    case "warning":
      return (
        <>
          <path d="m10.3 4.7-7.5 13A2 2 0 0 0 4.5 21h15a2 2 0 0 0 1.7-3.3l-7.5-13a2 2 0 0 0-3.4 0Z" />
          <path d="M12 9v4M12 17h.01" />
        </>
      );
    case "x":
      return <path d="M18 6 6 18M6 6l12 12" />;
    case "xCircle":
      return (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="m15 9-6 6M9 9l6 6" />
        </>
      );
  }
}
