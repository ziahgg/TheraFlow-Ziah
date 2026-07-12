/** Mirrors the RFC 7807 body every TheraFlow.Api error response returns
 * (see TheraFlow.Api.Middleware.ExceptionHandlingMiddleware). */
export interface ProblemDetails {
  status: number;
  title: string;
  detail: string;
  instance?: string;
}
