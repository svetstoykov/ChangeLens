import {
  useEffect,
  useRef,
  useState,
  type FormEvent,
  type KeyboardEvent,
  type RefObject,
} from "react";
import { normalizeActionError } from "../../Actions/Services/normalizeActionError";
import type { ActionError } from "../../Actions/Models/ActionError";
import { Icon } from "../../Visuals/Components/Icon";
import {
  geminiCreditsAddress,
  geminiCreditsNote,
  providerDefinition,
  providerDestination,
} from "../Constants/providerCatalog";
import {
  isProviderSettingsErrorCode,
  providerSettingsErrorCodes,
} from "../Constants/providerSettingsErrorCodes";
import type { ProviderSettingsClient } from "../Interfaces/ProviderSettingsClient";
import type { ProviderConnection } from "../Models/ProviderConnection";
import type { ProviderId } from "../Models/ProviderId";
import { providerIds } from "../Models/ProviderId";
import type { ProviderModelOption } from "../Models/ProviderModelOption";
import type { ProviderProfileSummary } from "../Models/ProviderProfileSummary";
import type { ProviderSettingsKey } from "../Models/ProviderSettingsKey";
import type { ProviderSettingsTestAndSaveRequest } from "../Models/ProviderSettingsTestAndSaveRequest";
import type { ProviderSettingsViewState } from "../Models/ProviderSettingsViewState";
import {
  describeProviderTestFailure,
  providerFailureField,
  type ProviderFailureField,
  type ProviderTestFailureCopy,
} from "../Services/describeProviderTestFailure";
import { reconcileSaveReply } from "../Services/providerSettingsReconciliation";

type KeyMode = "reuse" | "replace" | "new" | "none";
type ModelMode = "catalog" | "manual";

interface ModelsState {
  readonly status: "idle" | "loading" | "ready" | "error";
  readonly models: readonly ProviderModelOption[];
  readonly manualEntryAllowed: boolean;
}

interface DraftErrors {
  readonly provider?: string;
  readonly model?: string;
  readonly contextWindow?: string;
  readonly maxOutput?: string;
  readonly port?: string;
  readonly apiKey?: string;
}

interface ProviderSettingsDialogProps {
  readonly client: ProviderSettingsClient;
  readonly initialProfile: ProviderProfileSummary | null;
  readonly expectedRevision: string | null;
  readonly fallbackFocusRef: RefObject<HTMLElement | null>;
  readonly onSaved: (profile: ProviderProfileSummary) => void;
  readonly onStaleRevision: () => void;
  readonly onUnconfirmed: (
    state: ProviderSettingsViewState,
    message: string,
  ) => void;
  readonly onCancel: () => void;
}

const idleModels: ModelsState = {
  status: "idle",
  models: [],
  manualEntryAllowed: false,
};

const focusableSelector =
  'button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), a[href], [tabindex]:not([tabindex="-1"])';

const unconfirmedMessage =
  "The provider change could not be confirmed. Setup shows the saved provider settings as they are now.";

export function ProviderSettingsDialog({
  client,
  initialProfile,
  expectedRevision,
  fallbackFocusRef,
  onSaved,
  onStaleRevision,
  onUnconfirmed,
  onCancel,
}: ProviderSettingsDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const providerRef = useRef<HTMLSelectElement>(null);
  const modelRef = useRef<HTMLSelectElement | HTMLInputElement>(null);
  const contextWindowRef = useRef<HTMLInputElement>(null);
  const maxOutputRef = useRef<HTMLInputElement>(null);
  const portRef = useRef<HTMLInputElement>(null);
  const apiKeyRef = useRef<HTMLInputElement>(null);
  const errorRef = useRef<HTMLDivElement>(null);
  const previouslyFocusedElementRef = useRef<HTMLElement | null>(null);
  const modelsRequestRef = useRef(0);
  const proposedRevisionRef = useRef<string | null>(null);
  const pendingInitialModelRef = useRef<string | null>(
    initialProfile?.model ?? null,
  );
  const initialProviderRef = useRef<ProviderId | null>(
    initialProfile?.provider ?? null,
  );

  const [provider, setProvider] = useState<ProviderId | "">(
    initialProfile?.provider ?? "",
  );
  const [model, setModel] = useState(initialProfile?.model ?? "");
  const [modelMode, setModelMode] = useState<ModelMode>("catalog");
  const [contextWindow, setContextWindow] = useState(
    initialProfile === null ? "" : String(initialProfile.contextWindowTokens),
  );
  const [maxOutput, setMaxOutput] = useState(
    initialProfile === null ? "" : String(initialProfile.maxOutputTokens),
  );
  const [inputLimitTokens, setInputLimitTokens] = useState<number | null>(
    initialProfile?.inputLimitTokens ?? null,
  );
  const [port, setPort] = useState(
    initialProfile?.port === undefined ? "" : String(initialProfile.port),
  );
  const [apiKey, setApiKey] = useState("");
  const [keyMode, setKeyMode] = useState<KeyMode>(
    initialProfile === null
      ? "none"
      : initialProfile.connection === "apiKey" && initialProfile.keySaved
        ? "reuse"
        : initialProfile.connection === "local"
          ? "none"
          : "new",
  );
  const [models, setModels] = useState<ModelsState>(idleModels);
  const [attempted, setAttempted] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [reconciling, setReconciling] = useState(false);
  const [failure, setFailure] = useState<ProviderTestFailureCopy | null>(null);
  const [failureCode, setFailureCode] = useState<string | undefined>(undefined);
  const [readFailure, setReadFailure] = useState<ActionError | null>(null);

  useEffect(() => {
    const dialog = dialogRef.current;
    const fallbackFocus = fallbackFocusRef.current;
    previouslyFocusedElementRef.current =
      document.activeElement instanceof HTMLElement
        ? document.activeElement
        : null;
    if (dialog && !dialog.open) {
      dialog.showModal();
    }
    providerRef.current?.focus();
    return () => {
      if (dialog?.open) {
        dialog.close();
      }
      const previous = previouslyFocusedElementRef.current;
      if (previous?.isConnected) {
        previous.focus();
      } else {
        fallbackFocus?.focus();
      }
    };
  }, [fallbackFocusRef]);

  const initialProvider = initialProviderRef.current;
  useEffect(() => {
    if (initialProvider === null) return;
    void loadModels(initialProvider);
    // The initial profile is loaded once for the lifetime of the dialog.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (failure !== null) {
      const field = providerFailureField(failureCode);
      const fieldRef = focusRefForField(field);
      (fieldRef?.current ?? errorRef.current)?.focus();
      return;
    }
    if (readFailure !== null) {
      errorRef.current?.focus();
    }
  }, [failure, failureCode, readFailure]);

  async function loadModels(id: ProviderId): Promise<void> {
    const request = ++modelsRequestRef.current;
    setModels({ status: "loading", models: [], manualEntryAllowed: false });
    try {
      const result = await client.listProviderModels(id);
      if (request !== modelsRequestRef.current) return;
      setModels({
        status: "ready",
        models: result.models,
        manualEntryAllowed: result.manualEntryAllowed,
      });
      if (pendingInitialModelRef.current !== null && id === initialProvider) {
        const initialModel = pendingInitialModelRef.current;
        pendingInitialModelRef.current = null;
        if (!result.models.some((option) => option.id === initialModel)) {
          if (result.manualEntryAllowed) {
            setModelMode("manual");
          }
        }
      }
    } catch {
      if (request !== modelsRequestRef.current) return;
      setModels({ status: "error", models: [], manualEntryAllowed: false });
    }
  }

  function focusRefForField(field: ProviderFailureField) {
    switch (field) {
      case "provider":
        return providerRef;
      case "model":
        return modelRef;
      case "contextWindow":
        return contextWindowRef;
      case "maxOutput":
        return maxOutputRef;
      case "port":
        return portRef;
      case "apiKey":
        return apiKeyRef;
      default:
        return null;
    }
  }

  function changeProvider(next: ProviderId | "") {
    if (next === provider) return;
    pendingInitialModelRef.current = null;
    setProvider(next);
    setModel("");
    setModelMode("catalog");
    setContextWindow("");
    setMaxOutput("");
    setInputLimitTokens(null);
    setPort("");
    setApiKey("");
    setFailure(null);
    setFailureCode(undefined);
    setAttempted(false);
    if (next === "") {
      modelsRequestRef.current += 1;
      setModels(idleModels);
      return;
    }
    setKeyMode(next === "local" ? "none" : "new");
    void loadModels(next);
  }

  function changeCatalogModel(id: string) {
    setModel(id);
    setFailure(null);
    setFailureCode(undefined);
    const option = models.models.find((candidate) => candidate.id === id);
    if (option !== undefined) {
      setContextWindow(String(option.contextWindowTokens));
      setMaxOutput(String(option.maxOutputTokens));
      setInputLimitTokens(option.inputLimitTokens ?? null);
    }
  }

  function selectedModel(): ProviderModelOption | null {
    return models.models.find((option) => option.id === model) ?? null;
  }

  const definition =
    provider === "" ? null : providerDefinition(provider as ProviderId);
  const connection: ProviderConnection | null = definition?.connection ?? null;
  const parsedPort = parsePositiveWhole(port);
  const currentPort =
    provider === "local" &&
    parsedPort !== null &&
    parsedPort <= maximumPortNumber
      ? parsedPort
      : null;
  const destination =
    provider === ""
      ? ""
      : providerDestination(provider as ProviderId, currentPort);

  const effectiveModelMode: ModelMode =
    models.manualEntryAllowed && models.models.length === 0
      ? "manual"
      : modelMode;

  const parsedContextWindow = parsePositiveWhole(contextWindow);
  const parsedMaxOutput = parsePositiveWhole(maxOutput);
  const outputExceedsContext =
    parsedContextWindow !== null &&
    parsedMaxOutput !== null &&
    parsedMaxOutput > parsedContextWindow;
  const outputWarning =
    parsedMaxOutput !== null && parsedMaxOutput < minimumRecommendedOutput;

  const draftErrors = validateDraft({
    provider,
    model,
    manualModel: effectiveModelMode === "manual",
    contextWindow: parsedContextWindow,
    maxOutput: parsedMaxOutput,
    port: currentPort,
    requiresPort: provider === "local",
    requiresKey:
      connection === "apiKey" && keyMode !== "reuse" && apiKey.trim() === "",
  });
  const visibleErrors: DraftErrors = attempted
    ? draftErrors
    : outputExceedsContext
      ? { maxOutput: draftErrors.maxOutput }
      : {};

  const isPending = submitting || reconciling;
  const fieldsLocked = isPending || readFailure !== null;
  const closeLocked = isPending;
  const modelOption = selectedModel();

  async function submit(event: FormEvent<HTMLFormElement>): Promise<void> {
    event.preventDefault();
    if (isPending || provider === "" || definition === null) return;
    if (connection === null) return;

    setAttempted(true);
    setFailure(null);
    setFailureCode(undefined);
    setReadFailure(null);
    if (Object.keys(draftErrors).length > 0) {
      focusFirstInvalidField(draftErrors);
      return;
    }
    if (parsedContextWindow === null || parsedMaxOutput === null) return;

    const proposedRevision = crypto.randomUUID();
    proposedRevisionRef.current = proposedRevision;
    const submittedKey = apiKey.trim();
    setApiKey("");
    setAttempted(false);
    setSubmitting(true);
    try {
      const profile = await client.testAndSaveProvider(
        buildRequest({
          expectedRevision,
          proposedRevision,
          provider,
          connection,
          model: model.trim(),
          contextWindowTokens: parsedContextWindow,
          maxOutputTokens: parsedMaxOutput,
          inputLimitTokens:
            inputLimitTokens !== null &&
            inputLimitTokens > 0 &&
            inputLimitTokens <= parsedContextWindow
              ? inputLimitTokens
              : undefined,
          port: currentPort ?? undefined,
          keyMode,
          apiKey: submittedKey,
        }),
      );
      setSubmitting(false);
      onSaved(profile);
    } catch (reason: unknown) {
      const error = normalizeActionError(reason);
      const code = error.errors[0]?.code;
      if (isProviderSettingsErrorCode(code)) {
        setFailureCode(code);
        setFailure(describeProviderTestFailure(code));
        setSubmitting(false);
        if (code === providerSettingsErrorCodes.staleRevision) {
          onStaleRevision();
        }
        return;
      }
      await resolveLostSaveReply(proposedRevision);
    }
  }

  async function resolveLostSaveReply(proposedRevision: string): Promise<void> {
    setReconciling(true);
    try {
      const reconciliation = await reconcileSaveReply(client, proposedRevision);
      if (reconciliation.kind === "saved") {
        setSubmitting(false);
        onSaved(reconciliation.profile);
        return;
      }
      setSubmitting(false);
      onUnconfirmed(reconciliation.state, unconfirmedMessage);
    } catch (reason: unknown) {
      setReadFailure(normalizeActionError(reason));
      setSubmitting(false);
    } finally {
      setReconciling(false);
    }
  }

  async function retryRead(): Promise<void> {
    const proposedRevision = proposedRevisionRef.current;
    if (proposedRevision === null) return;
    setReadFailure(null);
    setReconciling(true);
    try {
      const reconciliation = await reconcileSaveReply(client, proposedRevision);
      if (reconciliation.kind === "saved") {
        onSaved(reconciliation.profile);
        return;
      }
      onUnconfirmed(reconciliation.state, unconfirmedMessage);
    } catch (reason: unknown) {
      setReadFailure(normalizeActionError(reason));
    } finally {
      setReconciling(false);
    }
  }

  function focusFirstInvalidField(errors: DraftErrors): void {
    const order: readonly (readonly [
      keyof DraftErrors,
      ProviderFailureField,
    ])[] = [
      ["provider", "provider"],
      ["model", "model"],
      ["contextWindow", "contextWindow"],
      ["maxOutput", "maxOutput"],
      ["port", "port"],
      ["apiKey", "apiKey"],
    ];
    for (const [key, field] of order) {
      if (errors[key] === undefined) continue;
      const ref = focusRefForField(field);
      ref?.current?.focus();
      return;
    }
  }

  function handleDialogKeyDown(event: KeyboardEvent<HTMLDialogElement>): void {
    if (event.key !== "Tab") return;
    const dialog = event.currentTarget;
    const focusable = Array.from(
      dialog.querySelectorAll<HTMLElement>(focusableSelector),
    ).filter((element) => element.getClientRects().length > 0);
    if (focusable.length === 0) return;
    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    if (first === undefined || last === undefined) return;
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first.focus();
    }
  }

  const title =
    initialProfile === null ? "Set up AI provider" : "Edit AI provider";

  return (
    <dialog
      className="repository-picker provider-dialog"
      ref={dialogRef}
      aria-labelledby="provider-settings-heading"
      aria-describedby="provider-settings-description"
      aria-modal="true"
      onCancel={(event) => {
        event.preventDefault();
        if (!closeLocked) onCancel();
      }}
      onKeyDown={handleDialogKeyDown}
    >
      <div className="repository-picker-hero">
        <span className="picker-illustration">
          <Icon name="sliders" />
        </span>
        <div>
          <p className="eyebrow">AI provider</p>
          <h2 id="provider-settings-heading">{title}</h2>
          <p id="provider-settings-description">
            Choose a provider, confirm its model limits, and test the connection
            before saving.
          </p>
        </div>
      </div>

      <form
        className="provider-dialog-form"
        onSubmit={(event) => void submit(event)}
      >
        <fieldset className="provider-dialog-fields" disabled={fieldsLocked}>
          <div className="provider-field">
            <label className="field-label" htmlFor="provider-select">
              Provider
            </label>
            <select
              ref={providerRef}
              id="provider-select"
              name="provider"
              value={provider}
              onChange={(event) =>
                changeProvider(event.target.value as ProviderId | "")
              }
            >
              <option value="" disabled>
                Choose a provider
              </option>
              {providerIds.map((id) => (
                <option key={id} value={id}>
                  {providerDefinition(id).label}
                </option>
              ))}
            </select>
            {visibleErrors.provider !== undefined ? (
              <p className="provider-field-error">{visibleErrors.provider}</p>
            ) : null}
            {definition === null ? null : (
              <p className="provider-field-hint">
                Connection:{" "}
                {definition.connection === "local" ? "Local server" : "API key"}
              </p>
            )}
          </div>

          <div className="provider-field">
            <label className="field-label" htmlFor="provider-model">
              Model
            </label>
            {provider === "" ? (
              <p className="provider-field-hint">
                Choose a provider to list its models.
              </p>
            ) : models.status === "loading" ? (
              <p className="provider-field-hint" role="status">
                <Icon name="refresh" className="spin-icon" />
                Loading models…
              </p>
            ) : models.status === "error" ? (
              <div className="provider-inline-error" role="alert">
                <span>Models could not be loaded.</span>
                <button
                  className="secondary-button"
                  type="button"
                  onClick={() => void loadModels(provider as ProviderId)}
                >
                  Retry
                </button>
              </div>
            ) : effectiveModelMode === "catalog" ? (
              <select
                ref={modelRef as RefObject<HTMLSelectElement>}
                id="provider-model"
                name="model"
                value={model}
                onChange={(event) => changeCatalogModel(event.target.value)}
              >
                <option value="" disabled>
                  Choose a model
                </option>
                {models.models.map((option) => (
                  <option key={option.id} value={option.id}>
                    {option.displayName} ·{" "}
                    {formatTokens(option.contextWindowTokens)} context
                  </option>
                ))}
                {model !== "" &&
                !models.models.some((option) => option.id === model) ? (
                  <option value={model}>{model}</option>
                ) : null}
              </select>
            ) : (
              <input
                ref={modelRef as RefObject<HTMLInputElement>}
                id="provider-model"
                name="model"
                value={model}
                placeholder="model-id"
                autoComplete="off"
                spellCheck={false}
                onChange={(event) => {
                  setModel(event.target.value);
                  setInputLimitTokens(null);
                }}
              />
            )}
            {models.status === "ready" &&
            models.manualEntryAllowed &&
            models.models.length > 0 ? (
              <button
                className="provider-inline-action"
                type="button"
                onClick={() => {
                  setInputLimitTokens(null);
                  setModelMode(
                    effectiveModelMode === "manual" ? "catalog" : "manual",
                  );
                }}
              >
                {effectiveModelMode === "manual"
                  ? "Choose from catalog"
                  : "Enter model ID"}
              </button>
            ) : null}
            {visibleErrors.model !== undefined ? (
              <p className="provider-field-error">{visibleErrors.model}</p>
            ) : null}
            {effectiveModelMode === "catalog" && modelOption !== null ? (
              <p className="provider-field-hint">
                Limits come from the bundled catalog and can be corrected from
                current provider documentation.
              </p>
            ) : null}
          </div>

          <div className="provider-limits">
            <div className="provider-field">
              <label className="field-label" htmlFor="provider-context-window">
                Context window
              </label>
              <input
                ref={contextWindowRef}
                id="provider-context-window"
                name="contextWindowTokens"
                inputMode="numeric"
                value={contextWindow}
                onChange={(event) => {
                  setContextWindow(event.target.value);
                  setInputLimitTokens(null);
                }}
              />
              <p className="provider-field-hint">
                Tokens. For example, 170,000 context tokens.
              </p>
              {visibleErrors.contextWindow !== undefined ? (
                <p className="provider-field-error">
                  {visibleErrors.contextWindow}
                </p>
              ) : null}
            </div>
            <div className="provider-field">
              <label className="field-label" htmlFor="provider-max-output">
                Maximum output
              </label>
              <input
                ref={maxOutputRef}
                id="provider-max-output"
                name="maxOutputTokens"
                inputMode="numeric"
                value={maxOutput}
                onChange={(event) => {
                  setMaxOutput(event.target.value);
                  setInputLimitTokens(null);
                }}
              />
              <p className="provider-field-hint">
                Tokens. For example, 96,000 maximum review output.
              </p>
              {visibleErrors.maxOutput !== undefined ? (
                <p className="provider-field-error">
                  {visibleErrors.maxOutput}
                </p>
              ) : null}
            </div>
          </div>

          {outputWarning && !outputExceedsContext ? (
            <p className="provider-warning" role="status">
              <Icon name="warning" />
              <span>
                Long responses may be incomplete below 96,000 maximum output
                tokens.
              </span>
            </p>
          ) : null}

          {provider !== "" && definition !== null ? (
            definition.connection === "local" ? (
              <div className="provider-field">
                <label className="field-label" htmlFor="provider-port">
                  Port
                </label>
                <input
                  ref={portRef}
                  id="provider-port"
                  name="port"
                  inputMode="numeric"
                  value={port}
                  onChange={(event) => setPort(event.target.value)}
                />
                <p className="provider-field-hint">
                  The local server port, from 1 to 65535.
                </p>
                {visibleErrors.port !== undefined ? (
                  <p className="provider-field-error">{visibleErrors.port}</p>
                ) : null}
              </div>
            ) : (
              <div className="provider-field">
                {keyMode === "reuse" ? (
                  <div className="provider-key-saved">
                    <span className="provider-key-saved-label">
                      <Icon name="check" />
                      Key saved
                    </span>
                    <button
                      className="secondary-button"
                      type="button"
                      onClick={() => {
                        setKeyMode("replace");
                        setApiKey("");
                      }}
                    >
                      Replace key
                    </button>
                  </div>
                ) : (
                  <>
                    <label className="field-label" htmlFor="provider-api-key">
                      API key
                    </label>
                    <input
                      ref={apiKeyRef}
                      id="provider-api-key"
                      name="apiKey"
                      type="password"
                      value={apiKey}
                      autoComplete="off"
                      spellCheck={false}
                      onChange={(event) => setApiKey(event.target.value)}
                    />
                    {visibleErrors.apiKey !== undefined ? (
                      <p className="provider-field-error">
                        {visibleErrors.apiKey}
                      </p>
                    ) : null}
                  </>
                )}
                {provider === "gemini" ? (
                  <p className="provider-key-note">
                    <a
                      href={geminiCreditsAddress}
                      target="_blank"
                      rel="noreferrer"
                    >
                      Claim Gemini API credits
                    </a>
                    . {geminiCreditsNote}
                  </p>
                ) : definition.keyNote !== null ? (
                  <p className="provider-key-note">{definition.keyNote}</p>
                ) : null}
              </div>
            )
          ) : null}

          <div className="provider-destination">
            <span className="field-label">Destination</span>
            <code>
              {destination === "" ? "Choose a provider" : destination}
            </code>
            <p className="provider-field-hint">
              Read-only. Requests go only to this fixed address.
            </p>
          </div>

          <div className="provider-test-notice">
            <Icon name="info" />
            <div>
              <p>
                Sends a short test message without repository data. This may use
                plan allowance, credits or paid usage.
              </p>
              <p>
                Destination:{" "}
                <code>{destination === "" ? "—" : destination}</code>
              </p>
            </div>
          </div>
        </fieldset>

        {failure !== null ? (
          <div
            ref={errorRef}
            className="provider-dialog-error"
            role="alert"
            tabIndex={-1}
          >
            <Icon name="alertOctagon" />
            <div>
              <strong>{failure.title}</strong>
              <p>{failure.message}</p>
            </div>
          </div>
        ) : null}

        {readFailure !== null ? (
          <div
            ref={errorRef}
            className="provider-dialog-error"
            role="alert"
            tabIndex={-1}
          >
            <Icon name="alertOctagon" />
            <div>
              <strong>The change could not be confirmed</strong>
              <p>
                ChangeLens could not read the saved provider settings after the
                reply was lost. Retry the check; it does not test or save again.
              </p>
              <button
                className="secondary-button"
                type="button"
                disabled={reconciling}
                onClick={() => void retryRead()}
              >
                {reconciling ? "Checking…" : "Retry check"}
              </button>
            </div>
          </div>
        ) : null}

        <footer className="repository-picker-actions provider-dialog-actions">
          <button
            className="secondary-button"
            type="button"
            disabled={closeLocked}
            onClick={onCancel}
          >
            Cancel
          </button>
          <button
            className="primary-button"
            type="submit"
            disabled={fieldsLocked || provider === ""}
            data-starting={submitting}
          >
            <Icon name={submitting || reconciling ? "refresh" : "check"} />
            {submitting
              ? "Testing…"
              : reconciling
                ? "Checking saved settings…"
                : "Test and save"}
          </button>
        </footer>
      </form>
    </dialog>
  );
}

const minimumRecommendedOutput = 96_000;
const maximumPortNumber = 65_535;
const maximumTokenNumber = 2_147_483_647;

function parsePositiveWhole(value: string): number | null {
  const trimmed = value.trim();
  if (!/^\d+$/.test(trimmed)) return null;
  const number = Number(trimmed);
  if (!Number.isSafeInteger(number)) return null;
  if (number <= 0 || number > maximumTokenNumber) return null;
  return number;
}

function formatTokens(value: number): string {
  return new Intl.NumberFormat("en-US").format(value);
}

function validateDraft(draft: {
  readonly provider: ProviderId | "";
  readonly model: string;
  readonly manualModel: boolean;
  readonly contextWindow: number | null;
  readonly maxOutput: number | null;
  readonly port: number | null;
  readonly requiresPort: boolean;
  readonly requiresKey: boolean;
}): DraftErrors {
  const errors: {
    provider?: string;
    model?: string;
    contextWindow?: string;
    maxOutput?: string;
    port?: string;
    apiKey?: string;
  } = {};

  if (draft.provider === "") {
    errors.provider = "Choose a provider.";
  }
  if (draft.provider !== "" && draft.model.trim().length === 0) {
    errors.model = draft.manualModel ? "Enter a model ID." : "Choose a model.";
  }
  if (draft.contextWindow === null) {
    errors.contextWindow = "Enter a positive whole number.";
  }
  if (draft.maxOutput === null) {
    errors.maxOutput = "Enter a positive whole number.";
  } else if (
    draft.contextWindow !== null &&
    draft.maxOutput > draft.contextWindow
  ) {
    errors.maxOutput = "Maximum output must not exceed the context window.";
  }
  if (draft.requiresPort && draft.port === null) {
    errors.port = "Enter a port between 1 and 65535.";
  }
  if (draft.requiresKey) {
    errors.apiKey = "Enter an API key.";
  }
  return errors;
}

function buildRequest(input: {
  readonly expectedRevision: string | null;
  readonly proposedRevision: string;
  readonly provider: ProviderId;
  readonly connection: ProviderConnection;
  readonly model: string;
  readonly contextWindowTokens: number;
  readonly maxOutputTokens: number;
  readonly inputLimitTokens: number | undefined;
  readonly port: number | undefined;
  readonly keyMode: KeyMode;
  readonly apiKey: string;
}): ProviderSettingsTestAndSaveRequest {
  return {
    expectedRevision: input.expectedRevision,
    proposedRevision: input.proposedRevision,
    provider: input.provider,
    connection: input.connection,
    model: input.model,
    contextWindowTokens: input.contextWindowTokens,
    maxOutputTokens: input.maxOutputTokens,
    ...(input.inputLimitTokens === undefined
      ? {}
      : { inputLimitTokens: input.inputLimitTokens }),
    ...(input.port === undefined ? {} : { port: input.port }),
    ...(input.connection === "local"
      ? {}
      : { key: buildKey(input.keyMode, input.apiKey) }),
  };
}

function buildKey(mode: KeyMode, apiKey: string): ProviderSettingsKey {
  if (mode === "reuse") {
    return { mode: "reuse" };
  }
  return { mode: "replace", apiKey };
}
