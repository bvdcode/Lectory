import { createElement, type ReactElement } from "react";
import CatalogShelfTile, {
  type CatalogShelfTileProps,
} from "./CatalogShelfTile";

export function renderCatalogShelfTile(
  props: CatalogShelfTileProps,
): ReactElement {
  return createElement(CatalogShelfTile, { ...props, key: props.id });
}
