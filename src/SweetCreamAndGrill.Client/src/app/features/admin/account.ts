import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { AuthService, AuthState } from '../../core/services/auth';
import { Notifications } from '../../core/services/feedback';
import { AdminPageHeader } from './presentation';

@Component({
  imports: [RouterLink, AdminPageHeader], styleUrl: './portal.scss',
  template: `<scg-admin-heading title="My Profile" description="Your signed-in operator account."/>
  <section class="card stack">
    @if (auth.user(); as user) {
      <dl><dt>First name</dt><dd>{{user.firstName}}</dd><dt>Last name</dt><dd>{{user.lastName}}</dd>
      <dt>Email address</dt><dd>{{user.email}}</dd><dt>Assigned roles</dt><dd>{{user.roles.join(', ')}}</dd>
      <dt>Account status</dt><dd>{{user.isActive ? 'Active' : 'Disabled'}}</dd></dl>
      <p>These details are read-only.</p><a routerLink="/admin/password">Change Password</a>
    }
  </section>`,
  styles: ['dd { margin: 0 0 1rem; overflow-wrap: anywhere } dt { font-weight: 600 }']
})
export class ProfilePage { readonly auth = inject(AuthState); }

// IdentityRegistration sets the minimum to 12 and retains Identity's default character rules.
// ChangePasswordRequest additionally limits the submitted password to 128 characters.
const rules = [
  {label: '12 to 128 characters', met: (s: string) => s.length >= 12 && s.length <= 128},
  {label: 'An uppercase letter (A–Z)', met: (s: string) => /[A-Z]/.test(s)},
  {label: 'A lowercase letter (a–z)', met: (s: string) => /[a-z]/.test(s)},
  {label: 'A digit (0–9)', met: (s: string) => /[0-9]/.test(s)},
  {label: 'A non-alphanumeric character', met: (s: string) => /[^a-zA-Z0-9]/.test(s)}
];

@Component({
  imports: [ReactiveFormsModule, MatButtonModule, AdminPageHeader], styleUrl: './portal.scss',
  template: `<scg-admin-heading title="Change Password" description="Update your credentials securely."/>
  <form class="card stack" [formGroup]="form" (ngSubmit)="submit()">
    <p>Updating your password signs you out on all devices.</p>
    @for (f of fields; track f.key) {
      <label [for]="f.key">{{f.label}}</label><div class="entry">
        <input [id]="f.key" [formControlName]="f.key" [autocomplete]="f.auto" maxlength="128" required
          [readOnly]="busy()" [attr.aria-describedby]="f.key==='next'?'requirements':null" [type]="visible()[f.key]?'text':'password'">
        <button type="button" mat-button [attr.aria-label]="(visible()[f.key]?'Hide ':'Show ')+f.label" [attr.aria-pressed]="visible()[f.key]" (click)="toggle(f.key)">{{visible()[f.key]?'Hide':'Show'}}</button></div>
    }
    <ul id="requirements">@for (rule of rules; track rule.label) {<li>{{rule.met(form.controls.next.value)?'Met':'Needed'}}: {{rule.label}}</li>}</ul>
    @if (form.controls.confirm.touched && form.hasError('mismatch')) {<p>New passwords do not match.</p>}
    @if (form.hasError('unchanged')) {<p>Choose a password different from your current password.</p>}
    <button class="btn" [disabled]="busy()">{{busy()?'Updating…':'Update Password'}}</button><p role="alert">{{message()}}</p>
  </form>`
})
export class PasswordPage {
  private readonly auth = inject(AuthService);
  private readonly notices = inject(Notifications);
  readonly rules = rules;
  readonly fields = [
    {key:'current', label:'Current password', auto:'current-password'},
    {key:'next', label:'New password', auto:'new-password'},
    {key:'confirm', label:'Confirm new password', auto:'new-password'}
  ] as const;
  readonly visible = signal({current:false, next:false, confirm:false});
  readonly message = signal('');
  readonly busy = signal(false);
  readonly form = inject(FormBuilder).nonNullable.group({
    current: ['', [Validators.required, Validators.maxLength(128)]],
    next: ['', [Validators.required, c => rules.every(r => r.met(c.value)) ? null : {policy:true}]],
    confirm: ['', Validators.required]
  }, {validators: c => {
    const {current, next, confirm} = c.value;
    if (next && next === current) return {unchanged:true};
    return confirm && next !== confirm ? {mismatch:true} : null;
  }});
  toggle(key: 'current'|'next'|'confirm') { this.visible.update(v => ({...v, [key]:!v[key]})); }
  async submit() {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    if (this.form.invalid) { this.message.set('Complete all fields, meet each requirement and confirm your new password.'); return; }
    this.message.set(''); this.busy.set(true);
    try {
      const {current, next, confirm} = this.form.getRawValue();
      await this.auth.changePassword(current, next, confirm);
      this.form.reset();
      this.notices.show('success', 'Password updated. Sign in with your new password.');
    } catch (e: unknown) {
      const status = typeof e==='object' && e && 'status' in e ? e.status : undefined;
      this.message.set(status===400?'Password rejected. Check your current password and the requirements.':status===429?'Too many attempts. Wait before trying again.':status===401 || status===403?'Session could not be verified. Sign in again.':'Password update not confirmed. Check your connection before retrying.');
    } finally { this.busy.set(false); }
  }
}
