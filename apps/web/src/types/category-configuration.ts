export type CategoryAttribute = {
  id: string;
  key: string;
  label: string;
  dataType: "text" | "number" | "boolean" | "single_choice" | "multi_choice" | "date" | "dimension";
  unit: string | null;
  isRequired: boolean;
  allowedValues: string[] | null;
  validation: Record<string, unknown> | null;
  sortOrder: number;
  source: "standard" | "seller";
};

export type TaxonomyCategory = {
  id: string;
  parentId: string | null;
  name: string;
  slug: string;
  sortOrder: number;
  attributes: CategoryAttribute[];
  children: TaxonomyCategory[];
};

export type SellerCustomCategory = {
  id: string;
  parentCategoryId: string | null;
  parentCustomCategoryId: string | null;
  name: string;
  description: string | null;
  sortOrder: number;
};

export type SellerCustomAttribute = {
  id: string;
  categoryId: string | null;
  customCategoryId: string | null;
  key: string;
  label: string;
  dataType: "text" | "number" | "boolean" | "single_choice" | "multi_choice";
  unit: string | null;
  isRequired: boolean;
  allowedValues: string[] | null;
  validation: Record<string, unknown> | null;
  sortOrder: number;
};

export type CategoryConfiguration = {
  version: number;
  completedAt: string | null;
  categoryIds: string[];
  attributeIds: string[];
  customCategories: SellerCustomCategory[];
  customAttributes: SellerCustomAttribute[];
};

export type CategoryConfigurationResponse = {
  taxonomy: TaxonomyCategory[];
  configuration: CategoryConfiguration;
};

export type SaveCategoryConfigurationInput = Omit<CategoryConfiguration, "completedAt"> & {
  complete: boolean;
};
