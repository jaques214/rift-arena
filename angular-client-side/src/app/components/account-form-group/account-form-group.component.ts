import { NgOptimizedImage } from '@angular/common';
import type { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, input, model, type OnInit, signal } from '@angular/core';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatOptionModule } from '@angular/material/core';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { DataDragonService } from '@services/data-dragon/data-dragon.service';
import { UserRestService } from '@services/user-rest/user-rest.service';
import type { FieldInput } from '@shared/utils';

/** Profile icon players equip to prove they own the account (see UserServices.VerificationIconId). */
export const VERIFICATION_ICON_ID = 7;

@Component({
  selector: 'app-account-form-group',
  templateUrl: './account-form-group.component.html',
  styleUrls: ['./account-form-group.component.css'],
  imports: [
    FormsModule,
    ReactiveFormsModule,
    MatFormFieldModule,
    MatSelectModule,
    MatOptionModule,
    MatIconModule,
    MatInputModule,
    MatButtonModule,
    NgOptimizedImage,
  ],
})
export class AccountFormGroupComponent implements OnInit {
  private restService = inject(UserRestService);
  protected dataDragon = inject(DataDragonService);

  value = input<string>('');
  formFields = input<FieldInput[]>([]);
  accountFlag = model<string>('');
  form!: FormGroup;
  message!: string;
  serverError = signal<string | null>(null);
  submitting = signal(false);

  protected readonly verificationIconId = VERIFICATION_ICON_ID;

  ngOnInit(): void {
    this.form = new FormGroup({
      gameName: new FormControl('', [Validators.required, Validators.maxLength(16)]),
      // Accept "#EUW" as well as "EUW"; tags are 3-5 characters.
      tagLine: new FormControl('', [Validators.required, Validators.pattern(/^#?[^#\s]{3,5}$/)]),
      region: new FormControl(null, [Validators.required]),
    });
  }

  onSubmitAccount(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { gameName, tagLine, region } = this.form.value;
    this.serverError.set(null);
    this.submitting.set(true);

    this.restService
      .addAccount(gameName.trim(), tagLine.trim().replace(/^#/, ''), region)
      .subscribe({
        next: () => window.location.reload(),
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          this.serverError.set(err.error?.message ?? 'Could not link the Riot account.');
        },
      });
  }

  getErrorMessage(name: string) {
    if (this.form.get(name)?.hasError('required')) {
      return 'You must enter a value';
    }

    switch (name) {
      case 'gameName':
        this.message = 'Game names are at most 16 characters';
        break;
      case 'tagLine':
        this.message = 'Tags are 3 to 5 characters, e.g. EUW';
        break;
      case 'region':
        this.message = "Region doesn't exist";
        break;
    }

    return this.form.get(name)?.invalid ? this.message : '';
  }
}
