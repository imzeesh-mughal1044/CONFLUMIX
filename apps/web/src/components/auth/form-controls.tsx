"use client";

import { forwardRef, useId, useState, type InputHTMLAttributes, type ReactNode } from "react";
import { LoadingButton } from "@/components/system/async-state";
import { EyeIcon, EyeOffIcon, GoogleIcon } from "./icons";

type FieldProps = InputHTMLAttributes<HTMLInputElement> & {
  label: string;
  error?: string;
  hint?: string;
};

export const Field = forwardRef<HTMLInputElement, FieldProps>(function Field(
  { label, error, hint, id: suppliedId, className, ...props },
  ref,
) {
  const generatedId = useId();
  const id = suppliedId ?? generatedId;
  const messageId = `${id}-message`;
  return (
    <div className={`field ${error ? "field--error" : ""} ${className ?? ""}`}>
      <label htmlFor={id}>{label}</label>
      <input
        ref={ref}
        id={id}
        aria-invalid={Boolean(error)}
        aria-describedby={error || hint ? messageId : undefined}
        {...props}
      />
      {(error || hint) && <p id={messageId} className="field-message">{error || hint}</p>}
    </div>
  );
});

export function PasswordField({ label, error, hint, id, ...props }: FieldProps) {
  const [visible, setVisible] = useState(false);
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const messageId = `${inputId}-message`;
  return (
    <div className={`field ${error ? "field--error" : ""}`}>
      <label htmlFor={inputId}>{label}</label>
      <div className="password-wrap">
        <input
          id={inputId}
          type={visible ? "text" : "password"}
          aria-invalid={Boolean(error)}
          aria-describedby={error || hint ? messageId : undefined}
          {...props}
        />
        <button
          type="button"
          className="visibility-button"
          onClick={() => setVisible((value) => !value)}
          aria-label={visible ? `Hide ${label.toLowerCase()}` : `Show ${label.toLowerCase()}`}
          aria-pressed={visible}
        >
          {visible ? <EyeOffIcon /> : <EyeIcon />}
        </button>
      </div>
      {(error || hint) && <p id={messageId} className="field-message">{error || hint}</p>}
    </div>
  );
}

export function SubmitButton({
  children,
  loading,
  disabled,
}: {
  children: ReactNode;
  loading?: boolean;
  disabled?: boolean;
}) {
  return (
    <LoadingButton
      className="primary-button"
      type="submit"
      loading={Boolean(loading)}
      loadingLabel="Please wait…"
      disabled={disabled}
    >
      {children}
    </LoadingButton>
  );
}

export function GoogleButton({
  loading,
  onClick,
  children = "Continue with Google",
  disabled,
}: {
  loading?: boolean;
  onClick: () => void;
  children?: ReactNode;
  disabled?: boolean;
}) {
  return (
    <LoadingButton
      className="secondary-button google-button"
      type="button"
      loading={Boolean(loading)}
      loadingLabel="Opening Google…"
      onClick={onClick}
      disabled={disabled}
    >
      <span className="google-button__icon" aria-hidden="true">
        <GoogleIcon />
      </span>
      <span className="google-button__label">{children}</span>
    </LoadingButton>
  );
}

export function AuthDivider({ label }: { label: string }) {
  return (
    <div className="auth-divider" role="separator" aria-label={label}>
      <span>{label}</span>
    </div>
  );
}
