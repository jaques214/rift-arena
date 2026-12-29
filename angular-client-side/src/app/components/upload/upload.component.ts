import { HttpClient, HttpErrorResponse, HttpEventType } from '@angular/common/http';
import { Component, inject, input, model, type OnInit, output, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Router } from '@angular/router';
import type { Team } from '@models/team';
import type { User } from '@models/user';
import { TeamRestService } from '@services/team-rest/team-rest.service';
import { UserRestService } from '@services/user-rest/user-rest.service';
import { environment } from '@src/environments/environment';

export type UploadResponse = {
  dbPath: string;
};

type TeamEditValues = {
  Name?: string;
  Password?: string;
  Email?: string;
  Tag?: string;
  Poster: string;
};

@Component({
  selector: 'app-upload',
  templateUrl: './upload.component.html',
  styleUrls: ['./upload.component.css'],
  imports: [MatButtonModule],
})
export class UploadComponent {
  private http = inject(HttpClient);
  private router = inject(Router);
  private teamRestService = inject(TeamRestService);
  private userRestService = inject(UserRestService);

  progress = signal(0);
  message = signal("")
  title = input.required<string>();
  onUploadFinished = output<UploadResponse>();
  teamUpdated = output<Team>();
  getUser = model<User>();
  userObj = input<User>();
  teamObj = input<Team>();
  editValues!: TeamEditValues;

  uploadFile = (files: FileList | null) => {
    if (!files || files.length === 0) return;

    const fileToUpload = <File>files[0];
    const formData = new FormData();
    formData.append('file', fileToUpload, fileToUpload.name);

    this.http
      .post<UploadResponse>(`${environment.apiUrl}/api/upload`, formData, {
        reportProgress: true,
        observe: 'events',
      })
      .subscribe({
        next: (event) => {
          if (event.type === HttpEventType.UploadProgress)
            this.progress.set(Math.round((100 * event.loaded) / (event.total ?? 0)));
          else if (event.type === HttpEventType.Response) {
            if (event.body === null) {
              console.error('Upload endpoint returned an empty response.');
              return;
            }
            this.message.set('Upload success.');
            this.onUploadFinished.emit(event.body);
            // The server stores the image under a name of its own; the poster must use that name.
            this.savePoster(event.body.dbPath);
          }
        },
        error: (err: HttpErrorResponse) => {
          this.message.set(err.error?.message ?? 'Upload failed.');
          console.error(err);
        },
      });
  };

  private savePoster(poster: string) {
    const team = this.teamObj();
    const user = this.userObj();

    if (team) {
      this.editValues = {
        Name: team.name,
        Tag: team.tag,
        Poster: poster,
      };
      this.teamRestService.updateTeam(this.editValues).subscribe({
        next: (updatedTeam) => this.teamUpdated.emit(updatedTeam),
        error: (err) => console.log(err),
      });
    } else if (this.router.url === '/profile' && user) {
      this.editValues = {
        Password: user.password,
        Email: user.email,
        Poster: poster,
      };
      this.userRestService.updateUser(this.editValues).subscribe({
        next: () => {
          this.getUser.set(user);
        },
        error: (err) => console.log(err),
      });
    }
  }
}
