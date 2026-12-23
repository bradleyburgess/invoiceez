import type { FunctionalComponent } from "vue";

export type DetailItem = {
  heading: string;
  content: string | FunctionalComponent | Component;
};

export type FormFieldError = {
  name?: string;
  message: string;
};

export type FormActions = {
  setErrors: (errors: FormFieldError[]) => void;
};
