import { useId, type InputHTMLAttributes } from 'react';

interface FormInputProps extends InputHTMLAttributes<HTMLInputElement> {
    label: string;
    containerClassName?: string;
    error?: string;
}

export const FormInput = ({label, containerClassName = '', className = '', error, id, ...inputProps}: FormInputProps) => {
    const generatedId = useId();
    const inputId = id ?? generatedId;

    return (
        <div className={containerClassName}>
            <label
                htmlFor={inputId}
                className="block text-xs font-semibold uppercase tracking-wide text-slate-500 mb-1.5"
            >
                {label}
            </label>
            <input
                id={inputId}
                className={`w-full px-3.5 py-2.5 rounded-lg border text-sm text-slate-800 disabled:bg-slate-50 disabled:text-slate-500 focus:outline-none focus:ring-2 transition-colors ${
                    error
                        ? 'border-red-300 focus:ring-red-500 focus:border-red-500'
                        : 'border-slate-200 focus:ring-emerald-500 focus:border-emerald-500'
                } ${className}`}
                {...inputProps}
            />
            {error && (
                <p className="mt-1 text-xs text-red-600">{error}</p>
            )}
        </div>
    );
};