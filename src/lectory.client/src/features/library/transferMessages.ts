import type { TFunction } from "i18next";
import { apiErrorMessage } from "../../shared/apiErrorMessage";
import { ApiError } from "../../shared/apiRequest";
import {
  CourseTransferError,
  type CourseTransferFailure,
} from "./courseTransferApi";

export const courseImportStatusLabel = {
  0: "library.transfer.copying",
  1: "library.transfer.complete",
  2: "library.transfer.failed",
  3: "library.transfer.removing",
} as const;

const failureLabels = {
  Dns: "library.transfer.failures.dns",
  Connection: "library.transfer.failures.connection",
  Timeout: "library.transfer.failures.timeout",
  SourceUnavailable: "library.transfer.failures.sourceUnavailable",
  SourceReserved: "library.transfer.failures.sourceReserved",
  SourceChanged: "library.transfer.failures.sourceChanged",
  SourceHttp: "library.transfer.failures.sourceHttp",
  InvalidResponse: "library.transfer.failures.invalidResponse",
  InvalidRange: "library.transfer.failures.invalidRange",
  InvalidLength: "library.transfer.failures.invalidLength",
  InvalidRevision: "library.transfer.failures.invalidRevision",
  EncodedResponse: "library.transfer.failures.encodedResponse",
  Interrupted: "library.transfer.failures.interrupted",
  InvalidMedia: "library.transfer.failures.invalidMedia",
  Storage: "library.transfer.failures.storage",
  Database: "library.transfer.failures.database",
  InvalidLink: "library.transfer.failures.invalidLink",
} as const satisfies Record<CourseTransferFailure["kind"], string>;

export function describeFailure(failure: CourseTransferFailure, t: TFunction) {
  const description = t(failureLabels[failure.kind], {
    status: failure.httpStatus,
  });
  return failure.httpStatus && failure.kind !== "SourceHttp"
    ? description + " (HTTP " + failure.httpStatus + ")"
    : description;
}

export function transferError(error: Error, t: TFunction) {
  if (error instanceof CourseTransferError) {
    return describeFailure(error.failure, t);
  }
  if (error instanceof ApiError) {
    switch (error.status) {
      case 410:
        return t("library.transfer.unavailableLink");
      case 422:
        return t("library.transfer.unavailableMedia");
      case 502:
        return t("library.transfer.unreachable");
    }
  }
  return apiErrorMessage(error, t);
}
