# CodePulse — Full-Stack Tech Blog Platform

CodePulse is a full-stack technical blogging platform built with **ASP.NET Core 8 Web API**, **Entity Framework Core**, **PostgreSQL**, and **Angular 16**. It features public article discovery, reader authentication (JWT + Google OAuth), persistent engagement (views, likes, comments), and a role-protected writer dashboard with live Markdown editing and media uploads.

---

## Features

### Public Reader Experience
- **Article Feed**: Server-side paginated blog feed with debounced case-insensitive search (title, description, author), category filter pills, and sorting (Newest First, Oldest First, Most Viewed).
- **Article Details**: Markdown rendering with syntax highlighting, reading time calculation, breadcrumb navigation, and related posts matched by shared categories.
- **Engagement**:
  - Persistent view counter incremented on article visits.
  - Database-backed likes per user (unique constraint per post and user).
  - Comment system with create and owner/admin delete support.
  - Share button using the Web Share API with clipboard fallback.

### Authentication & Role-Based Access
- **Email/Password Registration & Sign-In** powered by ASP.NET Core Identity and JWT Bearer tokens.
- **Google OAuth 2.0 Sign-In** verified server-side via `Google.Apis.Auth`.
- **Role-Based Authorization**:
  - `Reader` role assigned to newly registered users for liking and commenting.
  - `Writer` role required for creating, editing, publishing/drafting, and deleting posts and categories.
- **Welcome Notifications**: Asynchronous background welcome email (Resend API) and optional welcome SMS (Fast2SMS / Twilio) on registration.

### Writer / Admin Dashboard
- **Metrics Summary**: Overview cards for total posts, published posts, drafts, and total views.
- **Blog Post Management**: Searchable, sortable, paginated table showing Published/Draft status, categories, and engagement counts.
- **Split-Pane Markdown Editor**: Side-by-side Markdown input and live preview with automatic URL slug generation and form validation.
- **Media Library**: Image selector modal supporting local static file serving in development and Cloudinary storage in production.

---

## Tech Stack

| Layer | Technologies |
| --- | --- |
| **Backend** | ASP.NET Core 8 Web API, Entity Framework Core, Npgsql (PostgreSQL), ASP.NET Core Identity, JWT Bearer Authentication, Google.Apis.Auth, CloudinaryDotNet, Swashbuckle (Swagger) |
| **Frontend** | Angular 16, TypeScript, RxJS, Bootstrap 5, Bootstrap Icons, `ngx-markdown`, `ng-bootstrap`, `ngx-toastr`, `ngx-cookie-service`, `jwt-decode` |

---

## Project Structure

```text
CodePulse/
├── APIMaster/
│   └── CodePulse.API/
│       ├── Controllers/        # AuthController, BlogPostsController, CategoriesController, ImagesController
│       ├── Data/               # ApplicationDbContext, AuthDbContext
│       ├── Migrations/         # EF Core migrations for PostgreSQL
│       ├── Models/             # Domain entities (BlogPost, Category, BlogImage, BlogPostLike, BlogPostComment) & DTOs
│       ├── Repositories/       # Repository interfaces and implementations
│       ├── Services/           # NotificationService (email & SMS)
│       └── Program.cs          # DI, JWT, CORS, PostgreSQL, Cloudinary, Swagger setup
└── UI/
    └── codepulse/
        └── src/app/
            ├── Core/           # Navbar, Footer, AuthInterceptor
            ├── Features/       # Public (Home, BlogDetails), Auth (Login, Register, Guard), BlogPost, Category
            └── Shared/         # ImageSelector modal and shared models
```

---

## API Overview

| Resource | Endpoints | Access |
| --- | --- | --- |
| **Auth** | `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/google`, `GET /api/auth/google-client-id` | Public |
| **Blog Posts** | `GET /api/blogposts`, `GET /api/blogposts/count`, `GET /api/blogposts/{urlHandle}`, `GET /api/blogposts/{urlHandle}/related`, `POST /api/blogposts/{id}/view` | Public (Drafts visible to `Writer` only) |
| **Blog Posts (Admin)** | `GET /api/blogposts/stats`, `POST /api/blogposts`, `PUT /api/blogposts/{id}`, `DELETE /api/blogposts/{id}` | `Writer` |
| **Engagement** | `POST /api/blogposts/{id}/like`, `GET /api/blogposts/{id}/comments`, `POST /api/blogposts/{id}/comments`, `DELETE /api/blogposts/{id}/comments/{commentId}` | `GET` Public / `POST` & `DELETE` Authenticated |
| **Categories** | `GET /api/categories`, `GET /api/categories/count`, `GET /api/categories/{id}`, `POST/PUT/DELETE /api/categories` | `GET` Public / Write `Writer` |
| **Images** | `GET /api/images`, `POST /api/images` | Public |

Swagger UI is enabled at `/swagger` for interactive API exploration.

---
