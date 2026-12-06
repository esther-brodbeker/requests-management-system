# Client – Angular

The user interface of the Requests Management System, built with Angular 22.3 (standalone components and signals).
Setup, versions and the full run order are in the [main README](../README.md).

## Commands
Run from this folder. The API must be running on `http://localhost:5026`.

| Command | What it does |
|---|---|
| `npm ci` | Installs the exact versions in `package-lock.json` (first time only) |
| `npm start` | Starts the dev server on `http://localhost:4200` |
| `npm test -- --watch=false` | Runs the unit tests once (Vitest) |
| `npm run build` | Builds for production into `dist/` |

In PowerShell, if script execution blocks `npm`, use `npm.cmd` instead.

## API access
The app calls the API under `/api`. In development, [proxy.conf.json](proxy.conf.json) forwards `/api` to `http://localhost:5026` and removes the prefix. In production, the web server that serves the app has to forward `/api` to the API in the same way.

## Structure
All the request screens are in `src/app/requests/`:

| File or folder | Responsibility |
|---|---|
| `requests-api.service.ts` | Every call to the API |
| `request.models.ts`, `request-labels.ts` | API types and Hebrew labels |
| `request-list/` | The main screen: filters, search, sorting, paging and status updates |
| `request-summary/` | Totals by status and by priority |
| `status-history/` | The status history of a request |
| `status-editor/` | Choosing a new status in a row |
| `name-picker/` | A field with suggestions for organization and assignee names |
| `status-update.ts`, `http-errors.ts` | Sending a status update, and turning server errors into messages |
